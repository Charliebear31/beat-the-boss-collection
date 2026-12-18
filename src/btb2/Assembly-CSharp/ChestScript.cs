using System.Collections;
using UnityEngine;

public class ChestScript : MonoBehaviour
{
	public delegate void ChestTouchedDelegate(ChestScript iChestScript);

	public SpriteText chestLabel;

	public tk2dSprite glowSprite;

	public tk2dSprite backgroundSprite;

	public tk2dSprite contentCoins;

	public tk2dSprite contentDiamonds;

	public tk2dSprite contentHerats;

	public tk2dSprite contentWeaponPart;

	public GameObject rareWeaponPartPSPrefab;

	public GameObject legendaryWeaponPartPSPrefab;

	public int chestIndex;

	public bool isOpened;

	public bool isPicked;

	public Vector3 originalPosition;

	private GameObject rareWeaponPartPS;

	public ChestTouchedDelegate chestTouchedDelegate;

	public ChestContentInfo chestContentInfo { get; private set; }

	private void Awake()
	{
		originalPosition = base.transform.localPosition;
	}

	private void Start()
	{
		tk2dButton component = GetComponent<tk2dButton>();
		component.ButtonPressedEvent += tk2DButtonPressed;
		CloseChest();
	}

	private void Update()
	{
	}

	private void tk2DButtonPressed(tk2dButton source)
	{
		if (chestTouchedDelegate != null)
		{
			chestTouchedDelegate(this);
		}
	}

	private void ChestTouchedNGUIDelegate()
	{
		if (chestTouchedDelegate != null)
		{
			chestTouchedDelegate(this);
		}
	}

	public void SetChestContentInfo(ChestContentInfo iChestContentInfo)
	{
		chestContentInfo = iChestContentInfo;
		UpdateContentUI();
	}

	public void CloseChest()
	{
		isOpened = false;
		backgroundSprite.spriteId = backgroundSprite.GetSpriteIdByName("chestGameChestClose");
		UpdateContentUI();
		StopRarePS();
	}

	public void PickChest(float iJumpDur)
	{
		chestContentInfo.isPicked = true;
		StartCoroutine(DoJumpAnimation(iJumpDur));
	}

	public void OpenChest()
	{
		isOpened = true;
		backgroundSprite.spriteId = backgroundSprite.GetSpriteIdByName("chestGameChestOpen");
		UpdateContentUI();
	}

	private IEnumerator DoJumpAnimation(float iJumpDur)
	{
		float jumpHeight = 0.4f;
		Vector3 currentPos = base.transform.localPosition;
		Vector3 upPos = currentPos;
		upPos.y += jumpHeight;
		GHTool.MoveTo(base.gameObject, upPos, iJumpDur, 0f, EZAnimation.EASING_TYPE.SinusoidalOut, null, null);
		yield return new WaitForSeconds(iJumpDur + 0.001f);
		GHTool.MoveTo(base.gameObject, currentPos, iJumpDur * 2f, 0f, EZAnimation.EASING_TYPE.BounceOut, null, null);
		yield return new WaitForSeconds(iJumpDur * 3f);
		isOpened = true;
		isPicked = true;
		backgroundSprite.spriteId = backgroundSprite.GetSpriteIdByName("chestGameChestOpen");
		UpdateContentUI();
	}

	private void UpdateContentUI()
	{
		FontModel fontModel = GameModel.instance.fontModel;
		contentCoins.color = GHConst.COLOR_HIDDEN;
		contentDiamonds.color = GHConst.COLOR_HIDDEN;
		contentHerats.color = GHConst.COLOR_HIDDEN;
		contentWeaponPart.color = GHConst.COLOR_HIDDEN;
		glowSprite.color = GHConst.COLOR_HIDDEN;
		chestLabel.Color = GHConst.COLOR_HIDDEN;
		if (!isOpened)
		{
			return;
		}
		if (chestContentInfo.rewardType == RewardType.Coins)
		{
			contentCoins.color = GHConst.COLOR_REGULAR;
			chestLabel.SetFont(fontModel.coinFont, fontModel.coinMaterial);
			chestLabel.Color = GHConst.COLOR_REGULAR;
			chestLabel.Text = "x" + chestContentInfo.count;
		}
		else if (chestContentInfo.rewardType == RewardType.Diamonds)
		{
			contentDiamonds.color = GHConst.COLOR_REGULAR;
			chestLabel.SetFont(fontModel.diamondFont, fontModel.diamondMaterial);
			chestLabel.Color = GHConst.COLOR_REGULAR;
			chestLabel.Text = "x" + chestContentInfo.count;
		}
		else if (chestContentInfo.rewardType == RewardType.Heart)
		{
			contentHerats.color = GHConst.COLOR_REGULAR;
			chestLabel.SetFont(fontModel.heartFont, fontModel.heartMaterial);
			chestLabel.Color = GHConst.COLOR_REGULAR;
			chestLabel.Text = "x" + chestContentInfo.count;
		}
		else if (chestContentInfo.rewardType == RewardType.WeaponPart)
		{
			contentWeaponPart.color = GHConst.COLOR_REGULAR;
			GHTool.ChangeSprite(contentWeaponPart, "iconWeaponPart" + chestContentInfo.weaponPartID);
			WeaponPartRareness rareness = GameModel.instance.GetWeaponPartInfo(chestContentInfo.weaponPartID).rareness;
			if (rareness != 0)
			{
				PlayRarePS(rareness);
			}
		}
		else
		{
			Debug.LogError(string.Concat("GH: The reward type:", chestContentInfo.rewardType, " is not handled!"));
		}
		if (chestContentInfo.rewardType != 0)
		{
			glowSprite.color = GHConst.COLOR_REGULAR;
		}
	}

	private void PlayRarePS(WeaponPartRareness rareness)
	{
		if (rareWeaponPartPS == null)
		{
			rareWeaponPartPS = ((rareness != WeaponPartRareness.Rare) ? (Object.Instantiate(legendaryWeaponPartPSPrefab) as GameObject) : (Object.Instantiate(rareWeaponPartPSPrefab) as GameObject));
			rareWeaponPartPS.transform.parent = contentWeaponPart.transform;
			Vector3 localPosition = new Vector3(0f, 0f, 0.01f);
			rareWeaponPartPS.transform.localPosition = localPosition;
		}
	}

	private void StopRarePS()
	{
		if (rareWeaponPartPS != null)
		{
			Object.Destroy(rareWeaponPartPS);
		}
	}

	public void ResetChest()
	{
		CloseChest();
		isPicked = false;
		UpdateContentUI();
	}
}
