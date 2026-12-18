using System;
using System.Collections;
using UnityEngine;

public class JavelinLauncherBulletScript : MonoBehaviour
{
	public GameObject BulletImage2D;

	public GameObject BulletImageFPS;

	public AudioClip[] bulletSound;

	public bool lerping;

	protected bool relaunchStep;

	protected bool midStep;

	protected bool endStep;

	protected float relaunchTimer;

	protected float midTimer;

	protected float endTimer;

	protected Vector3 bulletInitPos = Vector3.zero;

	protected Vector3 bulletRelaunchPos = Vector3.zero;

	protected Vector3 bulletMidPos = Vector3.zero;

	protected Vector3 bulletHoldPos = Vector3.zero;

	protected Vector3 bulletEndPos = Vector3.zero;

	protected float bulletRelaunchTime;

	protected float bulletMidTime;

	protected float bulletEndTime;

	public virtual void set2DImage()
	{
		if (BulletImage2D != null)
		{
			BulletImage2D.SetActive(value: true);
		}
		if (BulletImageFPS != null)
		{
			BulletImageFPS.SetActive(value: false);
		}
	}

	public virtual void setFPSImage()
	{
		if (BulletImage2D != null)
		{
			BulletImage2D.SetActive(value: false);
		}
		if (BulletImageFPS != null)
		{
			BulletImageFPS.SetActive(value: true);
		}
	}

	public virtual IEnumerator LaunchBullet(Vector3 initPos, Vector3 relaunchPos, Vector3 midPos, Vector3 endPos, float relaunchTime, float midTime, float holdTime, float endTime, float endScale, C4WeaponScript bomb)
	{
		if (bulletSound != null)
		{
			bulletInitPos = initPos;
			bulletRelaunchPos = relaunchPos;
			bulletMidPos = midPos;
			bulletEndPos = endPos;
			bulletRelaunchTime = relaunchTime;
			bulletMidTime = midTime;
			bulletEndTime = endTime;
			base.gameObject.transform.position = initPos;
			relaunchStep = true;
			yield return new WaitForSeconds(relaunchTime);
			set2DImage();
			SoundManager.instance.PlaySound(bulletSound);
			midStep = true;
			relaunchStep = false;
			yield return new WaitForSeconds(midTime);
			midStep = false;
			Vector3 holdPos = midPos;
			holdPos.x = endPos.x;
			base.gameObject.transform.position = holdPos;
			bulletHoldPos = holdPos;
			yield return new WaitForSeconds(holdTime);
			Vector3 moveVector = endPos - holdPos;
			float lookAngle = Mathf.Atan2(moveVector.x, moveVector.y);
			Vector3 endRotation = new Vector3(0f, 0f, (0f - lookAngle) * 180f / (float)Math.PI);
			base.gameObject.transform.rotation = Quaternion.Euler(endRotation);
			base.gameObject.transform.localScale = new Vector3(endScale, endScale, 1f);
			endStep = true;
			yield return new WaitForSeconds(endTime);
			UnityEngine.Object.Destroy(base.gameObject);
			bomb.Explode();
		}
	}

	protected virtual void Update()
	{
		if (relaunchStep)
		{
			relaunchTimer += Time.deltaTime;
			base.gameObject.transform.position = Vector3.Lerp(bulletInitPos, bulletRelaunchPos, relaunchTimer / bulletRelaunchTime);
		}
		else if (midStep)
		{
			midTimer += Time.deltaTime;
			base.gameObject.transform.position = Vector3.Lerp(bulletRelaunchPos, bulletMidPos, midTimer / bulletMidTime);
		}
		else if (endStep)
		{
			endTimer += Time.deltaTime;
			base.gameObject.transform.position = Vector3.Lerp(bulletHoldPos, bulletEndPos, endTimer / bulletEndTime);
		}
	}

	public virtual void InitializeCustomization(SkinID skinID)
	{
		WeaponCustomizationSprite component = GetComponent<WeaponCustomizationSprite>();
		WeaponCustomizationSprite[] componentsInChildren = GetComponentsInChildren<WeaponCustomizationSprite>(includeInactive: true);
		WeaponCustomizationSprite[] array = null;
		if (component == null && componentsInChildren != null && componentsInChildren.Length > 0)
		{
			array = componentsInChildren;
		}
		else if (component != null && (componentsInChildren == null || componentsInChildren.Length <= 0))
		{
			array = new WeaponCustomizationSprite[1] { component };
		}
		else
		{
			if (!(component != null) || componentsInChildren == null || componentsInChildren.Length <= 0)
			{
				return;
			}
			array = new WeaponCustomizationSprite[componentsInChildren.Length + 1];
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				array[i] = componentsInChildren[i];
			}
			array[array.Length - 1] = component;
		}
		WeaponCustomizationSprite[] array2 = array;
		foreach (WeaponCustomizationSprite weaponCustomizationSprite in array2)
		{
			weaponCustomizationSprite.SetSkin(skinID);
		}
		setFPSImage();
	}
}
