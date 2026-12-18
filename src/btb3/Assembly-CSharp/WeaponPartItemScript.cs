using System.Collections;
using UnityEngine;

public class WeaponPartItemScript : MonoBehaviour
{
	public WeaponPartID weaponPartID;

	public tk2dSprite icon;

	public tk2dSprite iconBG;

	public tk2dSprite itemTopOpen;

	public tk2dSprite itemTopClosed;

	public tk2dSprite itemBottom;

	public ParticleEmitter emitPS;

	public AudioClip openSound;

	public AudioClip collectSound;

	protected const int BOX_INIT = -1;

	protected const int BOX_CLOSED = 0;

	protected const int BOX_OPENED = 1;

	protected const int BOX_DONE = 2;

	protected int boxState = -1;

	protected static float FLY_TIME = 1.5f;

	protected bool initialized;

	public virtual void Start()
	{
		if (!initialized)
		{
			if (itemTopOpen != null)
			{
				itemTopOpen.gameObject.SetActive(value: false);
			}
			if (itemTopClosed != null)
			{
				itemTopClosed.gameObject.SetActive(value: true);
			}
			if (icon != null)
			{
				icon.gameObject.SetActive(value: false);
			}
			weaponPartID = GameModel.instance.weaponModel.GetRandomDroppedWeaponPart();
			tk2dButton component = base.gameObject.GetComponent<tk2dButton>();
			component.viewCamera = HUD.instance.hudCamera;
			component.ButtonPressedEvent += WeaponPartClickedHandler;
			StartCoroutine(FlyToCenter());
			initialized = true;
		}
	}

	public void WeaponPartClickedHandler(tk2dButton iButton)
	{
		if (boxState == 0)
		{
			boxState = 1;
			if (itemTopOpen != null)
			{
				itemTopOpen.gameObject.SetActive(value: true);
			}
			if (itemTopClosed != null)
			{
				itemTopClosed.gameObject.SetActive(value: false);
			}
			if (emitPS != null)
			{
				emitPS.emit = true;
			}
			icon.gameObject.SetActive(value: true);
			GHTool.ChangeSprite(icon, "inventory" + weaponPartID);
			SoundManager.instance.PlaySound(openSound);
			StopCoroutine("AutoOpenBox");
			if (GameModel.isAmazonAppStore)
			{
				StartCoroutine("AutoOpenBox", 1f);
			}
			else
			{
				StartCoroutine("AutoOpenBox", 5f);
			}
		}
		else if (boxState == 1)
		{
			boxState = 2;
			GameModel.instance.weaponModel.IncrementWeaponPart(weaponPartID);
			SoundManager.instance.PlaySound(collectSound);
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
		if (emitPS != null)
		{
			emitPS.emit = false;
		}
		float fadeDuration = 1.5f;
		GHTool.MoveTo(icon.gameObject, HUD.instance.openMenuButton.transform.position - icon.transform.position, fadeDuration);
		GHTool.FadeTo(icon.gameObject, 0f, fadeDuration);
		GHTool.FadeTo(iconBG.gameObject, 0f, fadeDuration);
		GHTool.FadeTo(itemTopOpen.gameObject, 0f, 0.3f);
		GHTool.FadeTo(itemBottom.gameObject, 0f, 0.3f);
		yield return new WaitForSeconds(fadeDuration);
		Object.Destroy(base.gameObject);
	}

	protected IEnumerator FlyToCenter()
	{
		GHTool.MoveTo(base.gameObject, new Vector3(0f, 0f, -5f), FLY_TIME);
		GHTool.ScaleTo(base.gameObject, new Vector3(1f, 1f, 1f), FLY_TIME, 0f, EZAnimation.EASING_TYPE.QuadraticIn, null, null);
		yield return new WaitForSeconds(FLY_TIME);
		boxState = 0;
		StopCoroutine("AutoOpenBox");
		StartCoroutine("AutoOpenBox", 0.5f);
	}

	protected IEnumerator AutoOpenBox(float delay)
	{
		yield return new WaitForSeconds(delay);
		WeaponPartClickedHandler(null);
	}
}
