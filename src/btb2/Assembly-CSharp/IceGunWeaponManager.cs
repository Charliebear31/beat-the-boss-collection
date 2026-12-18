using System;
using System.Collections;
using UnityEngine;

public class IceGunWeaponManager : GunWeaponManager
{
	public GameObject[] iceGunHitPS;

	public GameObject[] iceGunCreatePS;

	public LineRenderer[] iceBeamLineRenderer;

	public Transform aimTransform;

	public Transform creatPSTransform;

	public LayerMask mask;

	public AudioSource iceGunAS;

	public AudioClip iceGunReloadSound;

	public GameObject BG;

	public Color[] colorBG = new Color[2]
	{
		Color.blue,
		Color.blue
	};

	public GameObject iceSpikePrefab;

	public float[] damage = new float[2] { 1f, 1f };

	public float[] coinsPerHit = new float[2] { 1f, 1.5f };

	public WoundID woundID;

	public float explosionForce = 1000f;

	public float chanceToCreateSpike = 0.5f;

	protected Collider lastHitCollider;

	protected bool canFire = true;

	protected bool canRetract;

	private GameObject iceGunHitGO;

	private GameObject iceGunCreateGO;

	private Vector3 contactedPoint = Vector3.zero;

	private LineRenderer iceBeamLR;

	protected override void Start()
	{
		base.Start();
		WeaponInfo weaponInfo = GameModel.instance.GetWeaponInfo(weaponID);
		weaponInfo.updatedWeaponLevelDelegate = (WeaponInfo.UpdatedWeaponLevelDelegate)Delegate.Combine(weaponInfo.updatedWeaponLevelDelegate, new WeaponInfo.UpdatedWeaponLevelDelegate(UpdatePSEffects));
		UpdatePSEffects(weaponInfo.weaponLevel);
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		WeaponInfo weaponInfo = GameModel.instance.GetWeaponInfo(weaponID);
		weaponInfo.updatedWeaponLevelDelegate = (WeaponInfo.UpdatedWeaponLevelDelegate)Delegate.Remove(weaponInfo.updatedWeaponLevelDelegate, new WeaponInfo.UpdatedWeaponLevelDelegate(UpdatePSEffects));
	}

	protected void UpdatePSEffects(WeaponLevel iWeaponLevel)
	{
		if (iceGunHitPS != null)
		{
			if (iceGunHitGO != null)
			{
				UnityEngine.Object.Destroy(iceGunHitGO);
			}
			iceGunHitGO = UnityEngine.Object.Instantiate(iceGunHitPS[GetWeaponLevel()], GHConst.POS_OFF_SCREEN, Quaternion.identity) as GameObject;
			if (iceGunHitGO != null)
			{
				iceGunHitGO.transform.parent = theTransform;
			}
		}
		if (iceGunCreatePS != null)
		{
			if (iceGunCreateGO != null)
			{
				UnityEngine.Object.Destroy(iceGunCreateGO);
			}
			iceGunCreateGO = UnityEngine.Object.Instantiate(iceGunCreatePS[GetWeaponLevel()], GHConst.POS_OFF_SCREEN, Quaternion.identity) as GameObject;
			if (iceGunCreateGO != null && creatPSTransform != null)
			{
				iceGunCreateGO.transform.parent = creatPSTransform;
			}
		}
		if (iceBeamLineRenderer != null)
		{
			LineRenderer[] array = iceBeamLineRenderer;
			foreach (LineRenderer lineRenderer in array)
			{
				lineRenderer.enabled = false;
			}
			iceBeamLR = iceBeamLineRenderer[GetWeaponLevel()];
		}
		if (BG != null && colorBG != null)
		{
			BG.GetComponent<tk2dSprite>().color = colorBG[GetWeaponLevel()];
		}
	}

	protected override void Update()
	{
		base.Update();
		if (canFire && justReloaded)
		{
			canFire = false;
			if (canRetract)
			{
				StartCoroutine(reloadAnimation());
			}
			else
			{
				iceBeamLR.enabled = false;
				if (iceGunHitGO != null)
				{
					iceGunHitGO.transform.position = GHConst.POS_OFF_SCREEN;
				}
				if (iceGunCreateGO != null)
				{
					iceGunCreateGO.transform.position = GHConst.POS_OFF_SCREEN;
				}
				if (iceGunAS != null)
				{
					iceGunAS.Stop();
				}
				if (iceGunReloadSound != null)
				{
					GHTool.PlaySound(iceGunReloadSound);
				}
			}
		}
		else if (!canFire && coolDownTimer <= 0f)
		{
			canFire = true;
		}
		else if (!canFire && canRetract)
		{
			iceBeamLR.SetPosition(0, muzzleTransform.position);
			iceBeamLR.SetPosition(1, iceGunHitGO.transform.position);
		}
		if (weaponActive && canFire && iceBeamLR != null)
		{
			iceBeamLR.enabled = true;
			Vector3 direction = aimTransform.position - muzzleTransform.position;
			if (Physics.Raycast(muzzleTransform.position, direction, out var hitInfo, 10f, mask))
			{
				lastHitCollider = hitInfo.collider;
				contactedPoint = hitInfo.point;
				contactedPoint.z = theTransform.position.z;
				iceBeamLR.SetPosition(0, muzzleTransform.position);
				iceBeamLR.SetPosition(1, contactedPoint);
				if (iceGunHitGO != null)
				{
					iceGunHitGO.transform.position = contactedPoint;
				}
				if (iceGunCreateGO != null)
				{
					iceGunCreateGO.transform.localPosition = Vector3.zero;
				}
				if (iceGunAS != null && !iceGunAS.isPlaying && GameModel.gameVolume == 1f)
				{
					iceGunAS.Play();
				}
			}
		}
		else if (canFire && iceBeamLR != null)
		{
			iceBeamLR.enabled = false;
			if (iceGunHitGO != null)
			{
				iceGunHitGO.transform.position = GHConst.POS_OFF_SCREEN;
			}
			if (iceGunCreateGO != null)
			{
				iceGunCreateGO.transform.position = GHConst.POS_OFF_SCREEN;
			}
			if (iceGunAS != null)
			{
				iceGunAS.Stop();
			}
		}
	}

	protected IEnumerator reloadAnimation()
	{
		if (iceGunHitGO != null && iceGunCreateGO != null)
		{
			iceGunHitGO.transform.parent = theTransform;
			iceGunHitGO.transform.Find("IceGunSmokePS").particleSystem.enableEmission = false;
			GHTool.MoveTo(iceGunHitGO, muzzleTransform.localPosition, 0.25f);
			yield return new WaitForSeconds(0.25f);
			iceBeamLR.enabled = false;
			iceGunHitGO.transform.position = GHConst.POS_OFF_SCREEN;
			iceGunCreateGO.transform.position = GHConst.POS_OFF_SCREEN;
			iceGunHitGO.transform.Find("IceGunSmokePS").particleSystem.enableEmission = true;
		}
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		float num = coolDownClick[GetWeaponLevel()];
		float num2 = coolDownAutoFire[GetWeaponLevel()];
		bool flag = false;
		justReloaded = false;
		if (!boss)
		{
			boss = PlayScene.instance.GetBoss();
		}
		switch (iTouchType)
		{
		case TouchType.OnBegan:
		{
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
			break;
		}
		case TouchType.OnEnded:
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
			if (WeaponTrigger != null && TriggerRotated)
			{
				WeaponTrigger.transform.Rotate(0f, 0f, flipScale * Mathf.Abs(TriggerRotation));
				TriggerRotated = false;
			}
		}
		if (flag)
		{
			ammoRemain--;
			if (lastHitCollider != null)
			{
				BodyPart component = lastHitCollider.gameObject.GetComponent<BodyPart>();
				if (component != null)
				{
					component.bossScript.AttackBoss(damage[GetWeaponLevel()], coinsPerHit[GetWeaponLevel()], woundID, weaponID, component);
					if (component.rigidbody != null)
					{
						component.rigidbody.AddExplosionForce(explosionForce, contactedPoint, 1f);
						if (component.transform.position.x > muzzleTransform.position.x)
						{
							PlayScene.instance.GetBossBodyTransform().rigidbody.AddForce(200f, 0f, 0f, ForceMode.Acceleration);
						}
						else
						{
							PlayScene.instance.GetBossBodyTransform().rigidbody.AddForce(-200f, 0f, 0f, ForceMode.Acceleration);
						}
					}
				}
				Collider[] array = Physics.OverlapSphere(contactedPoint, 0.3f);
				Collider[] array2 = array;
				foreach (Collider collider in array2)
				{
					if (!(collider == null) && collider.rigidbody != null)
					{
						collider.rigidbody.AddExplosionForce(explosionForce, contactedPoint, 0.3f, 0.5f);
					}
				}
				if (lastHitCollider.tag == GHConst.TAG_WALL && iceSpikePrefab != null && UnityEngine.Random.value < chanceToCreateSpike)
				{
					GameObject gameObject = PlayScene.instance.InstantiateManagedGO(iceSpikePrefab, contactedPoint, Quaternion.identity);
					if (gameObject != null && gameObject.GetComponent<IceGunSpikeScript>() != null)
					{
						gameObject.transform.parent = lastHitCollider.transform;
						IceGunSpikeScript component2 = gameObject.GetComponent<IceGunSpikeScript>();
						component2.damage = damage[GetWeaponLevel()];
						component2.coinsPerHit = coinsPerHit[GetWeaponLevel()];
						component2.cooldown = coolDownAutoFire[GetWeaponLevel()];
					}
				}
			}
			if (WeaponTrigger != null && !TriggerRotated)
			{
				WeaponTrigger.transform.Rotate(0f, 0f, (0f - flipScale) * Mathf.Abs(TriggerRotation));
				TriggerRotated = true;
			}
			if (pumpDelay.Length > 0)
			{
				DoPump(pumpDelay[GetWeaponLevel()]);
			}
			if (kickDist.Length > 0 && kickTime.Length > 0)
			{
				DoKick(iEndedPos - theTransform.position);
			}
			if (bulletShellPrefab != null && bulletShellPopTransform != null)
			{
				PopBulletShell(bulletShellPopTransform.position);
			}
		}
		if (iTouchType == TouchType.OnEnded)
		{
			theTransform.position = GHConst.POS_OFF_SCREEN;
			if (WeaponTrigger != null && TriggerRotated)
			{
				WeaponTrigger.transform.Rotate(0f, 0f, flipScale * Mathf.Abs(TriggerRotation));
				TriggerRotated = false;
			}
			weaponActive = false;
		}
	}
}
