using System.Collections;
using UnityEngine;

public class SpaceshipMechScript : MonoBehaviour
{
	public Transform LeftGunImage1;

	public Transform LeftGunImage2;

	public Transform RightGunImage1;

	public Transform RightGunImage2;

	public GameObject GunHitPS;

	public GameObject ScreenCrack;

	public GameObject MissilePrefab;

	public GameObject MissileCreatePS;

	public tk2dSprite Missile1;

	public tk2dSprite Missile2;

	public tk2dSprite Missile3;

	public tk2dSprite LightLeft;

	public tk2dSprite LightRight;

	public AudioClip GunFireSound;

	public AudioClip ScreenCrackSound;

	public ParticleSystem LeftGunSmokePS;

	public ParticleSystem RightGunSmokePS;

	private Color COLOR_INVISIBLE = new Color(1f, 1f, 1f, 0f);

	private Quaternion missileRotation = Quaternion.Euler(0f, 0f, 270f);

	private void Start()
	{
		StartCoroutine(PulsateLights());
		StartCoroutine(AutoFireGuns());
		StartCoroutine(AutoFireMissiles());
	}

	private IEnumerator PulsateLights()
	{
		if (!(LightLeft == null) && !(LightRight == null))
		{
			while (base.gameObject.activeSelf)
			{
				yield return new WaitForSeconds(10f);
				GHTool.FadeTo(LightLeft.gameObject, 1f, 0.5f);
				GHTool.FadeTo(LightRight.gameObject, 1f, 0.5f);
				yield return new WaitForSeconds(0.8f);
				GHTool.FadeTo(LightLeft.gameObject, 0f, 0.5f);
				GHTool.FadeTo(LightRight.gameObject, 0f, 0.5f);
			}
		}
	}

	private IEnumerator AutoFireGuns()
	{
		if (!(LeftGunImage1 == null) && !(LeftGunImage2 == null) && !(RightGunImage1 == null) && !(RightGunImage2 == null))
		{
			while (base.gameObject.activeSelf)
			{
				yield return new WaitForSeconds(Random.Range(120f, 180f));
				StartCoroutine(FireGuns());
			}
		}
	}

	private IEnumerator AutoFireMissiles()
	{
		while (base.gameObject.activeSelf)
		{
			yield return new WaitForSeconds(Random.Range(40f, 60f));
			int startNum = Random.Range(1, 4);
			if (Random.value < 0.8f)
			{
				StartCoroutine(FireMissile(startNum % 3));
				yield return new WaitForSeconds(0.3f);
			}
			if (Random.value < 0.8f)
			{
				StartCoroutine(FireMissile((startNum + 1) % 3));
				yield return new WaitForSeconds(0.3f);
			}
			if (Random.value < 0.8f)
			{
				StartCoroutine(FireMissile((startNum + 2) % 3));
			}
		}
	}

	private IEnumerator FireGuns()
	{
		BossScript boss = PlayScene.instance.GetBoss();
		float cameraDist = PlayScene.instance.mainCamera.nearClipPlane;
		Transform cameraT = PlayScene.instance.mainCamera.transform;
		LeftGunImage1.parent.gameObject.SetActive(value: true);
		RightGunImage1.parent.gameObject.SetActive(value: true);
		if (LeftGunSmokePS != null)
		{
			LeftGunSmokePS.enableEmission = true;
		}
		if (RightGunSmokePS != null)
		{
			RightGunSmokePS.enableEmission = true;
		}
		for (int i = 0; i < 20; i++)
		{
			LeftGunImage1.Rotate(0f, 0f, Random.Range(0, 360));
			LeftGunImage1.localPosition = Vector3.zero;
			RightGunImage1.Rotate(0f, 0f, Random.Range(0, 360));
			RightGunImage1.localPosition = Vector3.zero;
			LeftGunImage2.position = GHConst.POS_OFF_SCREEN;
			RightGunImage2.position = GHConst.POS_OFF_SCREEN;
			yield return new WaitForSeconds(0.1f);
			if (GunFireSound != null)
			{
				GHTool.PlaySound(GunFireSound);
			}
			LeftGunImage2.Rotate(0f, 0f, Random.Range(0, 360));
			LeftGunImage2.localPosition = Vector3.zero;
			RightGunImage2.Rotate(0f, 0f, Random.Range(0, 360));
			RightGunImage2.localPosition = Vector3.zero;
			LeftGunImage1.position = GHConst.POS_OFF_SCREEN;
			RightGunImage1.position = GHConst.POS_OFF_SCREEN;
			yield return new WaitForSeconds(0.1f);
			if (GunFireSound != null)
			{
				GHTool.PlaySound(GunFireSound);
			}
			if (boss != null)
			{
				boss.body.rigidbody.AddForce(Random.Range(-2f, 2f), Random.Range(-2f, 2f), 0f, ForceMode.VelocityChange);
				boss.AttackBoss(1f, 1f, WoundID.Cut, WeaponID.None, boss.body);
				if (GunHitPS != null)
				{
					PlayScene.instance.InstantiateManagedGO(GunHitPS, boss.body.transform.position + new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(-0.2f, 0.2f), -0.1f), Quaternion.identity);
				}
			}
			if (ScreenCrack != null && Random.value < 0.2f)
			{
				GameObject screenCrackGO = null;
				if (ScreenCrack != null)
				{
					screenCrackGO = PlayScene.instance.InstantiateManagedGO(ScreenCrack, boss.body.transform.position, Quaternion.identity);
				}
				if (screenCrackGO != null)
				{
					Vector3 newPos = screenCrackGO.transform.position;
					newPos += new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), 0f);
					newPos.z = cameraDist;
					screenCrackGO.transform.position = newPos;
					screenCrackGO.transform.parent = cameraT;
					screenCrackGO.transform.Rotate(Vector3.forward * Random.Range(0f, 360f));
				}
				if (ScreenCrackSound != null)
				{
					GHTool.PlaySound(ScreenCrackSound);
				}
			}
		}
		if (LeftGunSmokePS != null)
		{
			LeftGunSmokePS.enableEmission = false;
		}
		if (RightGunSmokePS != null)
		{
			RightGunSmokePS.enableEmission = false;
		}
		LeftGunImage1.parent.gameObject.SetActive(value: false);
		RightGunImage1.parent.gameObject.SetActive(value: false);
	}

	private IEnumerator FireMissile(int missileToFire)
	{
		if (!(Missile1 == null) && !(Missile2 == null) && !(Missile3 == null))
		{
			Vector3 muzzlePos2 = Vector3.zero;
			tk2dSprite missileSprite2 = null;
			switch (missileToFire)
			{
			case 1:
				muzzlePos2 = Missile1.transform.position;
				Missile1.color = COLOR_INVISIBLE;
				missileSprite2 = Missile1;
				break;
			case 2:
				muzzlePos2 = Missile2.transform.position;
				Missile2.color = COLOR_INVISIBLE;
				missileSprite2 = Missile2;
				break;
			default:
				muzzlePos2 = Missile3.transform.position;
				Missile3.color = COLOR_INVISIBLE;
				missileSprite2 = Missile3;
				break;
			}
			GameObject newMissile = Object.Instantiate(MissilePrefab, muzzlePos2 + new Vector3(0.2f, 0f, -0.1f), missileRotation) as GameObject;
			newMissile.GetComponent<WeaponScript>().InitWeaponScript(newMissile.transform.position, 0);
			newMissile.rigidbody.AddRelativeForce(Vector3.up * 600f, ForceMode.Acceleration);
			if (MissileCreatePS != null)
			{
				PlayScene.instance.InstantiateManagedGO(MissileCreatePS, muzzlePos2 + new Vector3(0f, 0f, -0.09f), missileRotation);
			}
			StartCoroutine(missileCooldown(missileSprite2));
		}
		yield break;
	}

	private IEnumerator missileCooldown(tk2dSprite missileSprite)
	{
		yield return new WaitForSeconds(5f);
		if (missileSprite != null)
		{
			missileSprite.color = Color.white;
		}
	}
}
