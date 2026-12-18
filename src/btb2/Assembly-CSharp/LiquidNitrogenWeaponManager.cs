using System.Collections;
using UnityEngine;

public class LiquidNitrogenWeaponManager : WeaponManager
{
	public GameObject LiquidNitrogenPS;

	public Transform muzzle;

	protected float initialAngle = -30f;

	private GameObject LiquidNitrogenPSGO;

	private ParticleSystem LNPS;

	protected override void Start()
	{
		base.Start();
		if (LiquidNitrogenPS != null)
		{
			LiquidNitrogenPSGO = Object.Instantiate(LiquidNitrogenPS, theTransform.position, Quaternion.identity) as GameObject;
		}
		if (LiquidNitrogenPSGO != null && muzzle != null)
		{
			LiquidNitrogenPSGO.transform.parent = muzzle.transform;
			LiquidNitrogenPSGO.transform.localPosition = Vector3.zero;
			LNPS = LiquidNitrogenPSGO.GetComponent<ParticleSystem>();
		}
	}

	protected IEnumerator startAnimation()
	{
		theTransform.Rotate(0f, 0f, initialAngle);
		GHTool.StopAnimation(base.gameObject);
		GHTool.RotateTo(base.gameObject, Vector3.zero, 0.3f);
		yield return new WaitForSeconds(0.1f);
		if (LNPS != null && !LNPS.enableEmission)
		{
			LNPS.enableEmission = true;
		}
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		iEndedPos.z = -0.54f;
		theTransform.position = iEndedPos;
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			StartCoroutine(startAnimation());
			break;
		case TouchType.OnEnded:
			theTransform.position = GHConst.POS_OFF_SCREEN;
			if (LNPS != null && LNPS.enableEmission)
			{
				LNPS.enableEmission = false;
			}
			break;
		}
		float sqrMagnitude = (iEndedPos - iBeganPos).sqrMagnitude;
		if (iTouchType == TouchType.OnBegan)
		{
			initialAutoFireTimer = coolDownInitialAutoFire;
			isAutoFiring = false;
			swipeTimer = 1f;
		}
		else
		{
			if (coolDownTimer > 0f)
			{
				return;
			}
			bool flag = false;
			switch (iTouchType)
			{
			case TouchType.OnMoved:
				if (initialAutoFireTimer < 0f && canAutoFire)
				{
					flag = true;
					isAutoFiring = true;
					coolDownTimer = coolDownAutoFire[GetWeaponLevel()];
				}
				break;
			case TouchType.OnEnded:
				if (swipeTimer > 0f)
				{
					if (sqrMagnitude > 400f)
					{
						flag = true;
						coolDownTimer = coolDownClick[GetWeaponLevel()];
					}
					else if (coolDownTimer <= 0f && !isAutoFiring)
					{
						flag = true;
						coolDownTimer = coolDownClick[GetWeaponLevel()];
					}
				}
				break;
			}
			if (flag)
			{
				CreateWeapon(iTouchedGO, iBeganPos, muzzle.position, 0f, iTouchType);
			}
		}
	}
}
