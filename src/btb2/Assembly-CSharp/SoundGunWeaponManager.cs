using System;
using System.Collections;
using UnityEngine;

public class SoundGunWeaponManager : GunWeaponManager
{
	public LineRenderer[] iceBeamLineRenderer;

	public Transform aimTransform;

	public LayerMask mask;

	public AudioSource iceGunAS;

	public AudioClip iceGunReloadSound;

	public GameObject BG;

	public Color[] colorBG = new Color[2]
	{
		Color.blue,
		Color.blue
	};

	public float[] damage = new float[2] { 1f, 1f };

	public float[] coinsPerHit = new float[2] { 1f, 1.5f };

	public WoundID woundID;

	public float explosionForce = 1000f;

	protected Collider lastHitCollider;

	protected bool canFire = true;

	protected bool canRetract;

	private Vector3 contactedPoint = Vector3.zero;

	private LineRenderer beamLR;

	private Vector3[] linePos = new Vector3[10];

	public GameObject[] linePS;

	private GameObject[] lineRingGOs = new GameObject[10];

	public GameObject[] beamHitPS;

	private GameObject beamHitGO;

	public ParticleEmitter beamCreatePS;

	public int maxEmits = 50;

	public int minEmits = 50;

	protected override void Start()
	{
		base.Start();
		WeaponInfo weaponInfo = GameModel.instance.GetWeaponInfo(weaponID);
		weaponInfo.updatedWeaponLevelDelegate = (WeaponInfo.UpdatedWeaponLevelDelegate)Delegate.Combine(weaponInfo.updatedWeaponLevelDelegate, new WeaponInfo.UpdatedWeaponLevelDelegate(UpdatePSEffects));
		UpdatePSEffects(weaponInfo.weaponLevel);
		if (beamCreatePS != null)
		{
			beamCreatePS.maxEmission = 0f;
			beamCreatePS.minEmission = 0f;
		}
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		WeaponInfo weaponInfo = GameModel.instance.GetWeaponInfo(weaponID);
		weaponInfo.updatedWeaponLevelDelegate = (WeaponInfo.UpdatedWeaponLevelDelegate)Delegate.Remove(weaponInfo.updatedWeaponLevelDelegate, new WeaponInfo.UpdatedWeaponLevelDelegate(UpdatePSEffects));
	}

	protected void UpdatePSEffects(WeaponLevel iWeaponLevel)
	{
		if (beamHitPS != null)
		{
			if (beamHitGO != null)
			{
				UnityEngine.Object.Destroy(beamHitGO);
			}
			beamHitGO = UnityEngine.Object.Instantiate(beamHitPS[GetWeaponLevel()], GHConst.POS_OFF_SCREEN, Quaternion.identity) as GameObject;
			if (beamHitGO != null)
			{
				beamHitGO.transform.parent = theTransform;
			}
		}
		if (iceBeamLineRenderer != null)
		{
			LineRenderer[] array = iceBeamLineRenderer;
			foreach (LineRenderer lineRenderer in array)
			{
				lineRenderer.enabled = false;
			}
			beamLR = iceBeamLineRenderer[GetWeaponLevel()];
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
				beamLR.enabled = false;
				if (beamHitGO != null)
				{
					beamHitGO.transform.position = GHConst.POS_OFF_SCREEN;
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
			ref Vector3 reference = ref linePos[0];
			reference = muzzleTransform.position;
			beamLR.SetPosition(0, muzzleTransform.position);
			ref Vector3 reference2 = ref linePos[9];
			reference2 = beamHitGO.transform.position;
			beamLR.SetPosition(9, beamHitGO.transform.position);
			Vector3 vector = linePos[9] - linePos[0];
			vector.x /= 9f;
			vector.y /= 9f;
			vector.z /= 9f;
			for (int i = 1; i < 9; i++)
			{
				Vector3 vector2 = linePos[i - 1];
				vector2 += vector;
				linePos[i] = vector2;
				beamLR.SetPosition(i, vector2);
			}
		}
		if (weaponActive && canFire && beamLR != null)
		{
			beamLR.enabled = true;
			Vector3 direction = aimTransform.position - muzzleTransform.position;
			if (!Physics.Raycast(muzzleTransform.position, direction, out var hitInfo, 10f, mask))
			{
				return;
			}
			lastHitCollider = hitInfo.collider;
			contactedPoint = hitInfo.point;
			contactedPoint.z = theTransform.position.z;
			ref Vector3 reference3 = ref linePos[0];
			reference3 = muzzleTransform.position;
			ref Vector3 reference4 = ref linePos[9];
			reference4 = contactedPoint;
			beamLR.SetPosition(0, muzzleTransform.position);
			beamLR.SetPosition(9, contactedPoint);
			Vector3 vector3 = linePos[9] - linePos[0];
			vector3.x /= 9f;
			vector3.y /= 9f;
			vector3.z /= 9f;
			for (int j = 1; j < 9; j++)
			{
				Vector3 vector4 = linePos[j - 1];
				vector4 += vector3;
				linePos[j] = vector4;
				beamLR.SetPosition(j, vector4);
				if (lineRingGOs[j] == null)
				{
					lineRingGOs[j] = UnityEngine.Object.Instantiate(linePS[GetWeaponLevel()], vector4, base.transform.rotation) as GameObject;
					if (GetWeaponLevel() == 1)
					{
						lineRingGOs[j].GetComponent<tk2dSprite>().color = Color.red;
					}
				}
				else
				{
					lineRingGOs[j].transform.position = vector4;
					lineRingGOs[j].transform.rotation = base.transform.rotation;
				}
			}
			if (beamHitGO != null)
			{
				beamHitGO.transform.position = contactedPoint;
			}
			if (iceGunAS != null && !iceGunAS.isPlaying && GameModel.gameVolume == 1f)
			{
				iceGunAS.Play();
			}
		}
		else if (canFire && beamLR != null)
		{
			beamLR.enabled = false;
			if (beamHitGO != null)
			{
				beamHitGO.transform.position = GHConst.POS_OFF_SCREEN;
			}
			if (iceGunAS != null)
			{
				iceGunAS.Stop();
			}
		}
	}

	protected IEnumerator reloadAnimation()
	{
		if (beamHitGO != null)
		{
			beamHitGO.transform.parent = theTransform;
			beamHitGO.transform.Find("IceGunSmokePS").particleSystem.enableEmission = false;
			GHTool.MoveTo(beamHitGO, muzzleTransform.localPosition, 0.25f);
			yield return new WaitForSeconds(0.25f);
			beamLR.enabled = false;
			beamHitGO.transform.position = GHConst.POS_OFF_SCREEN;
			beamHitGO.transform.Find("IceGunSmokePS").particleSystem.enableEmission = true;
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
			boss = PlayScene.instance.GetCurrentBoss();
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
			if (beamCreatePS != null)
			{
				beamCreatePS.maxEmission = maxEmits;
				beamCreatePS.minEmission = minEmits;
				if (GetWeaponLevel() == 1)
				{
					beamCreatePS.maxEmission *= 2f;
					beamCreatePS.minEmission *= 2f;
					beamCreatePS.gameObject.GetComponent<ParticleAnimator>().doesAnimateColor = true;
				}
			}
			break;
		}
		case TouchType.OnMoved:
		{
			Vector3 aimPosition = iEndedPos - theTransform.position;
			RotateLauncher(aimPosition);
			if (initialAutoFireTimer <= 0f && coolDownTimer <= 0f)
			{
				if (beamCreatePS != null)
				{
					beamCreatePS.maxEmission = maxEmits;
					beamCreatePS.minEmission = minEmits;
				}
				flag = true;
				coolDownTimer = num2;
			}
			break;
		}
		}
		if (ammoRemain <= 0)
		{
			for (int i = 1; i < 9; i++)
			{
				if (lineRingGOs[i] != null)
				{
					UnityEngine.Object.DestroyObject(lineRingGOs[i]);
				}
			}
			if (beamCreatePS != null)
			{
				beamCreatePS.maxEmission = 0f;
				beamCreatePS.minEmission = 0f;
			}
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
					if (boss == null)
					{
						boss = PlayScene.instance.GetCurrentBoss();
					}
					boss.PlaySoundAttackAction();
					if (GameModel.IsRatedR() && GetWeaponLevel() >= 1 && boss.currentHP <= damage[GetWeaponLevel()])
					{
						boss.HeadExplode();
					}
					component.bossScript.AttackBoss(damage[GetWeaponLevel()], coinsPerHit[GetWeaponLevel()], woundID, weaponID, component, iCanSetExpression: false);
					if (component.rigidbody != null)
					{
						component.rigidbody.AddExplosionForce(explosionForce, contactedPoint, 1f);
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
		if (iTouchType != TouchType.OnEnded)
		{
			return;
		}
		if (beamCreatePS != null)
		{
			beamCreatePS.maxEmission = 0f;
			beamCreatePS.minEmission = 0f;
		}
		for (int k = 1; k < 9; k++)
		{
			if (lineRingGOs[k] != null)
			{
				UnityEngine.Object.DestroyObject(lineRingGOs[k]);
			}
		}
		theTransform.position = GHConst.POS_OFF_SCREEN;
		if (WeaponTrigger != null && TriggerRotated)
		{
			WeaponTrigger.transform.Rotate(0f, 0f, flipScale * Mathf.Abs(TriggerRotation));
			TriggerRotated = false;
		}
		weaponActive = false;
	}
}
