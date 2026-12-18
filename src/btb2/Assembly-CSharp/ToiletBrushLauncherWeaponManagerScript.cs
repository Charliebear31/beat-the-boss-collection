using System.Collections;
using UnityEngine;

public class ToiletBrushLauncherWeaponManagerScript : GunWeaponManager
{
	private WeaponScript arrowBullet;

	public AudioClip bulletCreationSound;

	public static float shootingTime;

	protected float startShootingTime;

	public GameObject crossbowString;

	public string pulled;

	public string released;

	public tk2dSprite cleanBrush;

	public tk2dSprite dirtyBrush;

	public float dirtyBrushChance = 0.3f;

	private bool isDirty;

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		float num = coolDownClick[GetWeaponLevel()];
		float num2 = coolDownAutoFire[GetWeaponLevel()];
		bool flag = false;
		justReloaded = false;
		if (!boss)
		{
			boss = PlayScene.instance.GetCurrentBoss();
		}
		switch (iTouchType)
		{
		case TouchType.OnBegan:
		{
			shootingTime = 0f;
			startShootingTime = Time.time;
			weaponActive = true;
			Vector3 vector = Vector3.zero;
			if (boss != null)
			{
				vector = (boss.head.transform.position - iBeganPos).normalized;
			}
			Vector3 position = iBeganPos + vector * 0.3f;
			if (isGunInFrontOfBoss)
			{
				position.z = -0.54f;
			}
			else
			{
				position.z = -0.48f;
			}
			theTransform.position = position;
			if (boss != null)
			{
				RotateLauncher(theTransform.localPosition - boss.head.transform.position);
				flipScale = 1f;
				if (boss.head.transform.position.x < theTransform.position.x)
				{
					flipScale = -1f;
				}
				Vector3 localScale = theTransform.localScale;
				theTransform.localScale = new Vector3(flipScale * Mathf.Abs(localScale.x), localScale.y, localScale.z);
			}
			initialAutoFireTimer = coolDownInitialAutoFire;
			break;
		}
		case TouchType.OnMoved:
		{
			Vector3 aimPosition = iEndedPos - theTransform.position;
			RotateLauncher(aimPosition);
			if (initialAutoFireTimer <= 0f && coolDownTimer <= 0f)
			{
				flag = true;
				coolDownTimer = num2;
			}
			if (arrowBullet != null && arrowBullet.rigidbody != null)
			{
				if (crossbowString != null)
				{
					GHTool.SwitchImageTo(crossbowString, released);
				}
				cleanBrush.renderer.enabled = false;
				dirtyBrush.renderer.enabled = false;
				Vector3 iLaunchVector = theTransform.position - iEndedPos;
				iLaunchVector.z = 0f;
				arrowBullet.rigidbody.velocity = new Vector3(0f, 0f, 0f);
				LaunchWeapon(arrowBullet, iLaunchVector, launchForce, tapToAutoAim);
				arrowBullet = null;
				GHTool.PlaySound(bulletCreationSound, theTransform.position);
				if (kickDist.Length > 0 && kickTime.Length > 0)
				{
					DoKick(iEndedPos - theTransform.position);
				}
			}
			break;
		}
		case TouchType.OnEnded:
			shootingTime = 0f;
			if (arrowBullet != null)
			{
				arrowBullet.DestroyWeapon();
				arrowBullet = null;
			}
			if (allowManualFiring && coolDownTimer <= 0f)
			{
				flag = true;
				coolDownTimer = num;
			}
			break;
		}
		if (ammoRemain <= 0)
		{
			ReloadGun();
			flag = false;
			StartCoroutine(switchImageEnum());
		}
		if (flag)
		{
			shootingTime += Time.time - startShootingTime;
			startShootingTime = Time.time;
			ammoRemain--;
			WeaponScript weaponScript = CreateWeapon(iTouchedGO, theTransform.position, iEndedPos, launchForce, iTouchType);
			if (weaponScript == null)
			{
				return;
			}
			((ToiletBrushArrowWeaponScript)weaponScript).SetDirty(isDirty);
			if (pumpDelay.Length > 0)
			{
				DoPump(pumpDelay[GetWeaponLevel()]);
			}
			if (bulletShellPrefab != null && bulletShellPopTransform != null)
			{
				PopBulletShell(bulletShellPopTransform.position);
			}
		}
		if (iTouchType == TouchType.OnEnded)
		{
			theTransform.position = GHConst.POS_OFF_SCREEN;
			weaponActive = false;
		}
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
		if (gameObject != null)
		{
			weaponScript = gameObject.GetComponent<WeaponScript>();
			weaponScript.InitWeaponScript(iTouchedGO, muzzleTransform.position, (WeaponLevel)GetWeaponLevel());
			Vector3 forward = iBeganPos - iEndedPos;
			forward.z = 0f;
			Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, 1f));
			rotation.x = 0f;
			rotation.y = 0f;
			Transform transform = weaponScript.transform;
			transform.rotation = rotation;
			arrowBullet = weaponScript;
		}
		return weaponScript;
	}

	private IEnumerator switchImageEnum()
	{
		yield return new WaitForSeconds(pumpTime[GetWeaponLevel()]);
		if (crossbowString != null)
		{
			GHTool.SwitchImageTo(crossbowString, pulled);
		}
		isDirty = ((Random.value < dirtyBrushChance) ? true : false);
		dirtyBrush.renderer.enabled = isDirty;
		cleanBrush.renderer.enabled = !isDirty;
	}
}
