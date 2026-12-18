using System.Collections;
using UnityEngine;

public class WeaponPartItemScript : MonoBehaviour
{
	protected const int BOX_INIT = -1;

	protected const int BOX_CLOSED = 0;

	protected const int BOX_OPENED = 1;

	protected const int BOX_DONE = 2;

	public WeaponPartID weaponPartID;

	public tk2dSprite icon;

	public tk2dSprite itemTopOpen;

	public tk2dSprite itemTopClosed;

	public tk2dSprite itemBottom;

	public ParticleEmitter emitPS;

	public AudioClip openSound;

	public AudioClip collectSound;

	protected int boxState = -1;

	protected static float FLY_TIME = 1.5f;

	protected virtual void Start()
	{
		StartCoroutine(FlyToCenter());
	}

	public void InitScript(WeaponPartID iWeaponPartID, bool iShowReward)
	{
		if (icon == null)
		{
			Debug.LogError("GH: WeaponPartItemScript inspector variable not setup!");
			return;
		}
		if (iWeaponPartID == WeaponPartID.None)
		{
			Debug.LogError("GH: iWeaponPartID is NONE!");
			return;
		}
		weaponPartID = iWeaponPartID;
		if (iShowReward)
		{
			GHTool.ChangeSprite(icon, "iconWeaponPart" + weaponPartID);
			boxState = 1;
		}
		else
		{
			GHTool.ChangeSprite(icon, "hudTransparentPixel");
		}
		tk2dButton component = base.gameObject.GetComponent<tk2dButton>();
		component.viewCamera = PlayScene.instance.HUDCamera;
		component.ButtonPressedEvent += WeaponPartClickedHandler;
	}

	public void WeaponPartClickedHandler(tk2dButton iButton)
	{
		if (boxState == 0)
		{
			boxState = 1;
			if (itemTopOpen != null && itemBottom != null && itemTopClosed != null)
			{
				itemTopOpen.color = new Color(1f, 1f, 1f, 1f);
				itemTopClosed.color = new Color(0f, 0f, 0f, 0f);
			}
			if (emitPS != null)
			{
				emitPS.emit = true;
			}
			GHTool.ChangeSprite(icon, "iconWeaponPart" + weaponPartID);
			if (openSound != null)
			{
				GHTool.PlaySound(openSound);
			}
		}
		else if (boxState == 1)
		{
			GameModel.instance.AddWeaponPart(weaponPartID);
			boxState = 2;
			if (collectSound != null)
			{
				GHTool.PlaySound(collectSound);
			}
			GHTool.CreateNotificationPanel("Found weapon part: " + weaponPartID, 1f);
			StartCoroutine(FlyAwayAndFade());
		}
	}

	public void setColor(Color iColor)
	{
		if (itemBottom != null)
		{
			itemBottom.color = iColor;
		}
	}

	protected IEnumerator FlyAwayAndFade()
	{
		float fadeDuration = 1.5f;
		if (emitPS != null)
		{
			emitPS.emit = false;
		}
		GHTool.MoveTo(icon.gameObject, HUD.OPEN_BUTTON_IN_POS, fadeDuration);
		GHTool.FadeTo(icon.gameObject, 0f, fadeDuration);
		GHTool.FadeTo(itemTopOpen.gameObject, 0f, 0.3f);
		GHTool.FadeTo(itemBottom.gameObject, 0f, 0.3f);
		yield return new WaitForSeconds(fadeDuration);
		Object.Destroy(base.gameObject);
	}

	protected IEnumerator FlyToCenter()
	{
		GHTool.MoveTo(base.gameObject, new Vector3(0f, 0f, 0f), FLY_TIME);
		GHTool.ScaleTo(base.gameObject, new Vector3(1f, 1f, 1f), FLY_TIME, 0f, EZAnimation.EASING_TYPE.QuadraticIn, null, null);
		yield return new WaitForSeconds(FLY_TIME);
		boxState = 0;
	}
}
