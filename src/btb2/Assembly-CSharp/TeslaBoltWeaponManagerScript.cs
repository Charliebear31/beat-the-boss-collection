using System;
using UnityEngine;

public class TeslaBoltWeaponManagerScript : GunWeaponManager
{
	public ColliderDelegate boltCollider;

	public LightningScript lightning;

	public ColliderDelegate lightningCollider;

	private bool isShockingBoss = true;

	protected override void Start()
	{
		base.Start();
		boltCollider.collider.enabled = false;
		ColliderDelegate colliderDelegate = boltCollider;
		colliderDelegate.onTriggerEnter = (ColliderDelegate.OnTriggerDelegate)Delegate.Combine(colliderDelegate.onTriggerEnter, new ColliderDelegate.OnTriggerDelegate(OnTriggerEnterHandler));
		ColliderDelegate colliderDelegate2 = lightningCollider;
		colliderDelegate2.onTriggerEnter = (ColliderDelegate.OnTriggerDelegate)Delegate.Combine(colliderDelegate2.onTriggerEnter, new ColliderDelegate.OnTriggerDelegate(ShockBoss));
		ColliderDelegate colliderDelegate3 = lightningCollider;
		colliderDelegate3.onTriggerExit = (ColliderDelegate.OnTriggerDelegate)Delegate.Combine(colliderDelegate3.onTriggerExit, new ColliderDelegate.OnTriggerDelegate(StopShockBoss));
	}

	private void OnTriggerEnterHandler(Collider collider)
	{
		if (collider.tag == GHConst.TAG_BODY_PART)
		{
			boltCollider.collider.enabled = false;
			isShockingBoss = true;
		}
	}

	private void ShockBoss(Collider collider)
	{
		if (boss != null)
		{
			boss.PlayElectrifiedAction(iPlayUntilStopped: true);
		}
	}

	private void StopShockBoss(Collider collider)
	{
		if (boss != null)
		{
			boss.StopElectrifiedAction();
		}
	}

	private void LateUpdate()
	{
		if (isShockingBoss && boss != null)
		{
			Vector3 from = muzzleTransform.position - boss.head.transform.position;
			float num = Vector3.Angle(from, Vector3.up);
			lightning.gameObject.transform.localEulerAngles = new Vector3(0f, 0f, num + muzzleTransform.eulerAngles.z - 90f);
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
		if (!flag || isShockingBoss)
		{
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
