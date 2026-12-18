using System;
using System.Collections;
using UnityEngine;

public class WorkshopItemScript : MonoBehaviour
{
	public delegate void AssembleButtonDelegate(WorkshopItemScript iWorkshopItemScript);

	public delegate void WeaponBarClickedDelegate(WorkshopItemScript iWorkshopItemScript);

	public UIButton clickArea;

	public tk2dSprite weaponIcon;

	public SpriteText weaponName;

	public UIButton assembleButton;

	public SpriteText timer;

	public tk2dSprite speedUpButtonSlider;

	public SpriteText assembleLabel;

	public tk2dBaseSprite assembleBackgroundSprite;

	public SpriteText gotItLabel;

	public tk2dSprite coinIcon;

	public SpriteText coinText;

	public WorkshopWeaponPartItemScript weaponPart0;

	public WorkshopWeaponPartItemScript weaponPart1;

	public WorkshopWeaponPartItemScript weaponPart2;

	public bool isLoaded;

	public AssembleButtonScript assembleButtonScript;

	private int WEAPON_PART_COUNT = 3;

	private WorkshopWeaponPartItemScript[] allWeaponParts;

	private bool isAssembling;

	public WeaponInfo weaponInfo;

	private WeaponPartInfo weaponPart0Info;

	private WeaponPartInfo weaponPart1Info;

	private WeaponPartInfo weaponPart2Info;

	private float zDepth = -0.3f;

	public bool needToShowAssembling;

	public float showAssemblingDur = 2f;

	private float fastAssembleTime = -1f;

	private Vector3 originalWeaponIconPOS;

	private bool isFlyingCoinAway;

	public AssembleButtonDelegate assembleButtonDelegate;

	public WeaponBarClickedDelegate weaponBarClickedDelegate;

	public int indexInScrollList { get; private set; }

	public WeaponID weaponID { get; private set; }

	private void Awake()
	{
		allWeaponParts = new WorkshopWeaponPartItemScript[WEAPON_PART_COUNT];
		allWeaponParts[0] = weaponPart0;
		allWeaponParts[1] = weaponPart1;
		allWeaponParts[2] = weaponPart2;
	}

	private void Start()
	{
		SetFonts();
	}

	public void InitScript(WeaponID iWeaponID, AssembleButtonDelegate iAssembleButtonDelegate, WorkshopWeaponPartItemScript.WorkshopWeaponPartDelegate iWeaponPartButtonDelegate, WeaponBarClickedDelegate iWeaponBarClickedDelegate, int iIndex)
	{
		clickArea.AddInputDelegate(WorkshopItemClicked);
		if (iWeaponID == WeaponID.None)
		{
			Debug.LogError(string.Concat("SetupWorkshopitem -> WeaponID: ", iWeaponID, " cannot be NONE!"));
			return;
		}
		indexInScrollList = iIndex;
		weaponInfo = GameModel.instance.GetWeaponInfo(iWeaponID);
		weaponID = iWeaponID;
		if (!isLoaded)
		{
			GHTool.ChangeSprite(weaponIcon, "iconWeapon" + iWeaponID);
		}
		originalWeaponIconPOS = weaponIcon.transform.localPosition;
		weaponName.Text = weaponInfo.GetWeaponName();
		timer.Text = string.Empty;
		coinText.Text = ((int)weaponInfo.costCoin).ToString();
		assembleButtonDelegate = (AssembleButtonDelegate)Delegate.Combine(assembleButtonDelegate, iAssembleButtonDelegate);
		weaponBarClickedDelegate = (WeaponBarClickedDelegate)Delegate.Combine(weaponBarClickedDelegate, iWeaponBarClickedDelegate);
		for (int i = 0; i < allWeaponParts.Length; i++)
		{
			WeaponPartInfo weaponPartInfo = GameModel.instance.GetWeaponPartInfo(GameModel.instance.GetWeaponPartID(iWeaponID, i));
			if (weaponPartInfo != null && allWeaponParts[i] != null)
			{
				allWeaponParts[i].InitScript(weaponPartInfo.weaponPartID, iWeaponPartButtonDelegate);
			}
		}
		UpdateAssembleButton();
		assembleButton.AddInputDelegate(AssembleButtonHandler);
		clickArea.AddInputDelegate(BarClicked);
		gotItLabel.Text = Localization.GetLocalizedString(84);
		fastAssembleTime = GameModel.instance.getFastAssembleTime(weaponID);
		isLoaded = true;
	}

	private void WeaponPartClicked(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			MonoBehaviour.print("weapon part clicked:");
		}
	}

	private void WorkshopItemClicked(ref POINTER_INFO ptr)
	{
		if (ptr.evt != POINTER_INFO.INPUT_EVENT.TAP)
		{
		}
	}

	public void UpdateAssembleButton()
	{
		WeaponLevel weaponLevel = weaponInfo.weaponLevel;
		bool flag = false;
		switch (weaponLevel)
		{
		case WeaponLevel.Assembling:
			gotItLabel.Color = GHConst.COLOR_HIDDEN;
			assembleLabel.Color = GHConst.COLOR_REGULAR;
			speedUpButtonSlider.color = GHConst.COLOR_REGULAR;
			assembleBackgroundSprite.color = GHConst.COLOR_REGULAR;
			GHTool.ChangeSprite(assembleBackgroundSprite, "workshopAssemblingBarBackground");
			assembleButton.enabled = true;
			flag = true;
			if (!isFlyingCoinAway)
			{
				coinIcon.color = GHConst.COLOR_HIDDEN;
				coinText.Color = GHConst.COLOR_HIDDEN;
			}
			fastAssembleTime = GameModel.instance.getFastAssembleTime(weaponID);
			break;
		case WeaponLevel.Unlocked:
		case WeaponLevel.Maxed:
			gotItLabel.Color = GHConst.COLOR_REGULAR;
			assembleLabel.Color = GHConst.COLOR_HIDDEN;
			speedUpButtonSlider.color = GHConst.COLOR_HIDDEN;
			timer.Text = string.Empty;
			assembleBackgroundSprite.color = GHConst.COLOR_HIDDEN;
			assembleButton.enabled = false;
			if (!isFlyingCoinAway)
			{
				coinIcon.color = GHConst.COLOR_HIDDEN;
				coinText.Color = GHConst.COLOR_HIDDEN;
			}
			break;
		case WeaponLevel.ToBeCollected:
			gotItLabel.Color = GHConst.COLOR_HIDDEN;
			assembleLabel.Color = GHConst.COLOR_REGULAR;
			speedUpButtonSlider.color = GHConst.COLOR_REGULAR;
			SetSpeedUpSlider(1f);
			GHTool.ChangeSprite(assembleBackgroundSprite, "workshopAssemblingBarBackground");
			assembleBackgroundSprite.color = GHConst.COLOR_REGULAR;
			assembleButton.enabled = true;
			flag = false;
			timer.Text = string.Empty;
			assembleLabel.Text = Localization.GetLocalizedString(85);
			if (!isFlyingCoinAway)
			{
				coinIcon.color = GHConst.COLOR_HIDDEN;
				coinText.Color = GHConst.COLOR_HIDDEN;
			}
			break;
		case WeaponLevel.Locked:
		{
			bool flag2 = true;
			for (int i = 0; i < allWeaponParts.Length; i++)
			{
				WeaponPartInfo weaponPartInfo = GameModel.instance.GetWeaponPartInfo(GameModel.instance.GetWeaponPartID(weaponID, i));
				if (weaponPartInfo != null && weaponPartInfo.count < 1)
				{
					flag2 = false;
				}
			}
			Color cOLOR_REGULAR;
			if (flag2)
			{
				assembleLabel.Text = Localization.GetLocalizedString(86);
				cOLOR_REGULAR = GHConst.COLOR_REGULAR;
				GHTool.ChangeSprite(assembleBackgroundSprite, "workshopAssemblingBarBackground");
			}
			else
			{
				assembleLabel.Text = Localization.GetLocalizedString(87);
				cOLOR_REGULAR = GHConst.COLOR_REGULAR;
				GHTool.ChangeSprite(assembleBackgroundSprite, "workshopAssembleButton");
			}
			gotItLabel.Color = GHConst.COLOR_HIDDEN;
			speedUpButtonSlider.color = GHConst.COLOR_HIDDEN;
			assembleLabel.Color = cOLOR_REGULAR;
			assembleBackgroundSprite.color = cOLOR_REGULAR;
			assembleButton.enabled = true;
			if (!isFlyingCoinAway)
			{
				coinIcon.color = cOLOR_REGULAR;
				coinText.Color = cOLOR_REGULAR;
			}
			break;
		}
		}
		if (flag)
		{
			if (!isAssembling)
			{
				isAssembling = true;
				UpdateSpeedUpButton();
				StartCoroutine(RunAssemblingTimer());
			}
		}
		else
		{
			isAssembling = false;
		}
	}

	public void FlyCoinAway()
	{
		isFlyingCoinAway = true;
		Vector3 iPosition = new Vector3(0f, 0.1f, 0f);
		float num = 1f;
		GHTool.MoveBy(coinIcon.gameObject, iPosition, num);
		GHTool.MoveBy(coinText.gameObject, iPosition, num);
		GHTool.FadeTo(coinIcon.gameObject, 0f, num * 0.55f);
		GHTool.FadeText(coinText, 0f, num);
	}

	public void UpdateCount()
	{
		weaponPart0.UpdateIconCount();
		weaponPart1.UpdateIconCount();
		weaponPart2.UpdateIconCount();
	}

	public void UpdateTimer()
	{
		float num = 3.73f;
		if (weaponInfo.weaponLevel == WeaponLevel.Assembling)
		{
			float num2 = weaponInfo.assembleTime * 60f;
			if (num2 < 3f)
			{
				num2 = 3f;
			}
			TimeSpan iTime = TimeSpan.FromSeconds(num2) - (GameModel.instance.GetCurrentDateTime() - weaponInfo.assembleStartTime);
			timer.Text = GHTool.GetTimeSpanInString(iTime);
			float speedUpSlider = (num2 - (float)(iTime.TotalSeconds - 1.0)) / num2;
			if (fastAssembleTime != -1f)
			{
				speedUpSlider = (fastAssembleTime - (float)(iTime.TotalSeconds - 1.0)) / fastAssembleTime;
			}
			SetSpeedUpSlider(speedUpSlider);
		}
		else if (weaponInfo.weaponLevel == WeaponLevel.ToBeCollected)
		{
			isAssembling = false;
			UpdateAssembleButton();
		}
		else
		{
			isAssembling = false;
			speedUpButtonSlider.color = GHConst.COLOR_HIDDEN;
		}
	}

	private void SetSpeedUpSlider(float iPercent)
	{
		float num = 3.63f;
		float num2 = num * iPercent;
		float num3 = 0.05f;
		if (num2 < num3)
		{
			num2 = num3;
		}
		if (num2 > num)
		{
			num2 = num;
		}
		speedUpButtonSlider.scale = new Vector3(num2, 1f, 1f);
	}

	public void OpenPopBarUpDelegate(GameObject iSender)
	{
		WorkshopWeaponPartItemScript component = iSender.GetComponent<WorkshopWeaponPartItemScript>();
		if (component == null)
		{
			Debug.LogError("<WorkshopWeaponPartItemScript> is missing in the WorkShopItem (parent) -> WeaponPart (child)");
		}
	}

	private IEnumerator RunAssemblingTimer()
	{
		while (isAssembling)
		{
			yield return new WaitForSeconds(1f);
			UpdateTimer();
		}
	}

	private IEnumerator RunUpdateSpeedUpButtonAgain(float iDur)
	{
		yield return new WaitForSeconds(iDur);
		UpdateSpeedUpButton();
	}

	private void UpdateSpeedUpButton()
	{
		WeaponLevel weaponLevel = weaponInfo.weaponLevel;
		if (weaponLevel == WeaponLevel.Assembling)
		{
			double totalSeconds = (GameModel.instance.GetCurrentDateTime() - weaponInfo.assembleStartTime).TotalSeconds;
			if (needToShowAssembling)
			{
				assembleLabel.Text = Localization.GetLocalizedString(88) + "...";
				StartCoroutine(RunUpdateSpeedUpButtonAgain(2f));
			}
			else
			{
				StartCoroutine(RunSpeedUpAnimation());
				assembleLabel.Text = Localization.GetLocalizedString(78);
			}
		}
	}

	private IEnumerator RunSpeedUpAnimation()
	{
		while (isAssembling)
		{
			StartCoroutine(PlaySpeedUpAnimation());
			yield return new WaitForSeconds(3f);
		}
	}

	private IEnumerator PlaySpeedUpAnimation()
	{
		float JUMP_UP_DUR = 0.15f;
		float JUMP_UP_DIST = 0.07f;
		float JUMP_UP_DUR_2 = 0.1f;
		float JUMP_UP_DIST_2 = 0.03f;
		GHTool.MoveBy(assembleLabel.gameObject, new Vector3(0f, JUMP_UP_DIST, 0f), JUMP_UP_DUR, 0f, EZAnimation.EASING_TYPE.CubicOut, null, null);
		yield return new WaitForSeconds(JUMP_UP_DUR);
		GHTool.MoveBy(assembleLabel.gameObject, new Vector3(0f, 0f - JUMP_UP_DIST, 0f), JUMP_UP_DUR, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
		yield return new WaitForSeconds(JUMP_UP_DUR);
		GHTool.MoveBy(assembleLabel.gameObject, new Vector3(0f, JUMP_UP_DIST_2, 0f), JUMP_UP_DUR_2, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
		yield return new WaitForSeconds(JUMP_UP_DUR_2);
		GHTool.MoveBy(assembleLabel.gameObject, new Vector3(0f, 0f - JUMP_UP_DIST_2, 0f), JUMP_UP_DUR_2, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
	}

	public void ShakeWeaponIcon()
	{
		StopCoroutine("ShakeWeaponIconEnum");
		StartCoroutine("ShakeWeaponIconEnum");
	}

	private IEnumerator ShakeWeaponIconEnum()
	{
		float JUMP_UP_DUR = 0.15f;
		float JUMP_UP_DIST = 0.07f;
		float JUMP_UP_DUR_2 = 0.1f;
		float JUMP_UP_DIST_2 = 0.03f;
		GHTool.StopAnimation(weaponIcon.gameObject);
		weaponIcon.transform.localPosition = originalWeaponIconPOS;
		yield return new WaitForSeconds(0.5f);
		for (int i = 0; i < 4; i++)
		{
			GHTool.MoveBy(weaponIcon.gameObject, new Vector3(0f, JUMP_UP_DIST, 0f), JUMP_UP_DUR, 0f, EZAnimation.EASING_TYPE.CubicOut, null, null);
			yield return new WaitForSeconds(JUMP_UP_DUR);
			GHTool.MoveBy(weaponIcon.gameObject, new Vector3(0f, 0f - JUMP_UP_DIST, 0f), JUMP_UP_DUR, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
			yield return new WaitForSeconds(JUMP_UP_DUR);
			GHTool.MoveBy(weaponIcon.gameObject, new Vector3(0f, JUMP_UP_DIST_2, 0f), JUMP_UP_DUR_2, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
			yield return new WaitForSeconds(JUMP_UP_DUR_2);
			GHTool.MoveBy(weaponIcon.gameObject, new Vector3(0f, 0f - JUMP_UP_DIST_2, 0f), JUMP_UP_DUR_2, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
			yield return new WaitForSeconds(2f);
		}
	}

	public Transform GetAssembleButtonTransform()
	{
		return assembleBackgroundSprite.transform;
	}

	private void SetFonts()
	{
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetWorkshopItemWeaponNameFont(weaponName);
		fontModel.SetWorkshopItemAssembleLabelFont(assembleLabel);
		fontModel.SetWorkshopItemGotItLabelFont(gotItLabel);
	}

	private void AssembleButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP && assembleButtonDelegate != null)
		{
			assembleButtonDelegate(this);
		}
	}

	private void WeaponPartButtonHandler(WeaponPartID weaponPartID)
	{
		MonoBehaviour.print("weapon part button pressed (workshop items cript):" + weaponPartID);
	}

	private void BarClicked(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP && weaponBarClickedDelegate != null)
		{
			weaponBarClickedDelegate(this);
		}
	}
}
