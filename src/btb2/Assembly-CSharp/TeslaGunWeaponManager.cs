using System.Collections;
using UnityEngine;

public class TeslaGunWeaponManager : FlakcannonWeaponManagerScript
{
	public GameObject chargePS;

	public AudioClip chargeSound;

	private bool beingTouched;

	protected override void Start()
	{
		base.Start();
		chargePS.SetActive(value: true);
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (coolDownTimer <= 0f && initialAutoFireTimer <= 0f)
		{
			StartCoroutine("DisableForABit", chargePS);
		}
		if (iTouchType == TouchType.OnBegan)
		{
			beingTouched = true;
		}
		base.WeaponManagerAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
		if (iTouchType == TouchType.OnEnded)
		{
			beingTouched = false;
		}
	}

	private IEnumerator DisableForABit(GameObject go)
	{
		go.SetActive(value: false);
		yield return new WaitForSeconds(0.3f);
		if (beingTouched)
		{
			GHTool.PlaySound(chargeSound);
		}
		go.SetActive(value: true);
	}
}
