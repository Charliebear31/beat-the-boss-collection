using System;
using System.Collections;
using UnityEngine;

public class PumpkinSeedGunWeaponManagerScript : FlakcannonWeaponManagerScript
{
	public GameObject pumpkinClip;

	protected override void ReloadGun()
	{
		justReloaded = true;
		ammoRemain = ammoCount[GetWeaponLevel()];
		coolDownTimer = reloadTime[GetWeaponLevel()];
		if ((bool)clip && (bool)pumpkinClip)
		{
			StartCoroutine(executeReloadAnimation(reloadTime[GetWeaponLevel()]));
			StartCoroutine(executeReloadPumpkinAnimation(reloadTime[GetWeaponLevel()]));
		}
		else
		{
			StartCoroutine(WaitAndPlayReloadSound(reloadTime[GetWeaponLevel()] / 2f));
		}
	}

	protected IEnumerator executeReloadPumpkinAnimation(float waitSeconds)
	{
		GameObject oldClip = UnityEngine.Object.Instantiate(pumpkinClip) as GameObject;
		if (oldClip != null)
		{
			Transform clipT = pumpkinClip.transform;
			Transform oldClipT = oldClip.transform;
			Vector3 originalPos = clipT.localPosition;
			clipT.position = GHConst.POS_OFF_SCREEN;
			oldClipT.parent = theTransform;
			oldClipT.localScale = clipT.localScale;
			oldClipT.localPosition = originalPos;
			oldClipT.rotation = clipT.rotation;
			yield return new WaitForSeconds(waitSeconds * 0.2f);
			if (reloadSound != null)
			{
				GHTool.PlaySound(reloadSound, theTransform.position);
			}
			oldClip.AddComponent<Rigidbody>();
			oldClip.AddComponent<CapsuleCollider>();
			oldClip.rigidbody.constraints = (RigidbodyConstraints)56;
			oldClip.collider.material.bounciness = 1f;
			oldClip.rigidbody.mass = 2f;
			destroyThisTimed script = oldClip.AddComponent<destroyThisTimed>();
			script.destroyTime = clipDestroyTime;
			oldClipT.parent = null;
			float angle = theTransform.rotation.eulerAngles.z * (float)Math.PI / 180f;
			float x = Mathf.Cos(angle) * (0f - flipScale) + UnityEngine.Random.Range(-0.2f, 0.2f);
			float y = Mathf.Sin(angle) * (0f - flipScale) + UnityEngine.Random.Range(-0.2f, 0.2f);
			Vector3 aimVector = new Vector3(x, y, 0f);
			oldClip.rigidbody.AddForce(aimVector * clipEjectForce);
			yield return new WaitForSeconds(waitSeconds * 0.5f);
			clipT.localPosition = originalPos;
			if (reloadSound2 != null)
			{
				GHTool.PlaySound(reloadSound2, theTransform.position);
			}
		}
	}
}
