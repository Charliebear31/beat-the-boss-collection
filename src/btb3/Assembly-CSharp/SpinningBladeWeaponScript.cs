using System;
using UnityEngine;

public class SpinningBladeWeaponScript : WeaponScript
{
	private GameObject spinner;

	public float maxSpinSpeed = 18f;

	public float hangTime;

	public float startHangTime;

	public float[] burnCoolDownTime = new float[2] { 1f, 1f };

	protected float burnCoolDownTimer;

	protected float betweenSoundsTimer;

	public float betweenSoundsTime = 1f;

	public float forceToImpulse = 200f;

	protected override void Start()
	{
		base.Start();
		hangTime = 0f;
		startHangTime = 0f;
		Transform transform = base.gameObject.transform.Find("SpinningTorchSpinner");
		if (transform != null)
		{
			spinner = transform.gameObject;
		}
		SpinningBladeScript[] componentsInChildren = base.gameObject.GetComponentsInChildren<SpinningBladeScript>();
		SpinningBladeScript[] array = componentsInChildren;
		foreach (SpinningBladeScript spinningBladeScript in array)
		{
			spinningBladeScript.flameTriggerDelegate = (SpinningBladeScript.FlameTriggerDelegate)Delegate.Combine(spinningBladeScript.flameTriggerDelegate, new SpinningBladeScript.FlameTriggerDelegate(BladeTriggerHelper));
		}
	}

	protected override void Update()
	{
		base.Update();
		burnCoolDownTimer -= Time.deltaTime;
		betweenSoundsTimer -= Time.deltaTime;
		if (PlayScene.instance.GetBoss().IsBeingDragged() || PlayScene.instance.GetBossBodyTransform().position.y < -0.7f)
		{
			startHangTime = 0f;
			hangTime = 0f;
		}
	}

	protected virtual void BladeTriggerHelper(Collider iCollider)
	{
		if (!(iCollider.gameObject.tag == GHConst.TAG_BODY_PART))
		{
			return;
		}
		if (startHangTime == 0f)
		{
			startHangTime = Time.time;
		}
		hangTime += Time.time - startHangTime;
		startHangTime = Time.time;
		if (hangTime >= 10f)
		{
			Debug.Log("Objective Unlocked");
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia33, 1);
		}
		if (burnCoolDownTimer <= 0f)
		{
			spinner.GetComponent<Rigidbody>().AddTorque(Vector3.forward * forceToImpulse, ForceMode.Impulse);
			SendBossDamage(iCollider.gameObject.GetComponent<BodyPart>());
			burnCoolDownTimer = burnCoolDownTime[base.weaponLevelInInt];
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
		}
		if (betweenSoundsTimer <= 0f)
		{
			if (collideBossSounds != null)
			{
				SoundManager.instance.PlaySound(collideBossSounds, base.transform.position, 0.7f);
			}
			betweenSoundsTimer = betweenSoundsTime * (1f - spinner.GetComponent<Rigidbody>().angularVelocity.z / spinner.GetComponent<Rigidbody>().maxAngularVelocity);
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
	}

	public override void DestroyWeapon()
	{
		PlayScene.instance.InstantiateManagedGO(explosionPSOnWallPrefab[base.weaponLevelInInt], base.transform.position, base.transform.rotation);
		base.DestroyWeapon();
	}
}
