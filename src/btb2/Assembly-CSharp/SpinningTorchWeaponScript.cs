using System;
using UnityEngine;

public class SpinningTorchWeaponScript : WeaponScript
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
		Transform transform = base.gameObject.transform.FindChild("SpinningTorchSpinner");
		if (transform != null)
		{
			spinner = transform.gameObject;
			spinner.rigidbody.AddTorque(Vector3.forward * 10f, ForceMode.VelocityChange);
			spinner.rigidbody.maxAngularVelocity = maxSpinSpeed;
		}
		SpinningTorchFlameScript[] componentsInChildren = base.gameObject.GetComponentsInChildren<SpinningTorchFlameScript>();
		SpinningTorchFlameScript[] array = componentsInChildren;
		foreach (SpinningTorchFlameScript spinningTorchFlameScript in array)
		{
			spinningTorchFlameScript.flameTriggerDelegate = (SpinningTorchFlameScript.FlameTriggerDelegate)Delegate.Combine(spinningTorchFlameScript.flameTriggerDelegate, new SpinningTorchFlameScript.FlameTriggerDelegate(FlameTriggerHelper));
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

	protected virtual void FlameTriggerHelper(Collider iCollider)
	{
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (startHangTime == 0f)
			{
				startHangTime = Time.time;
			}
			hangTime += Time.time - startHangTime;
			startHangTime = Time.time;
			if (hangTime >= 10f && GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective58).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective58);
			}
			if (burnCoolDownTimer <= 0f)
			{
				spinner.rigidbody.AddTorque(Vector3.forward * forceToImpulse, ForceMode.Impulse);
				SendBossDamage(iCollider.gameObject.GetComponent<BodyPart>());
				burnCoolDownTimer = burnCoolDownTime[base.weaponLevelInInt];
				DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
			}
			if (betweenSoundsTimer <= 0f)
			{
				GHTool.PlaySound(collideBossSounds, base.transform.position);
				betweenSoundsTimer = betweenSoundsTime * (1f - spinner.rigidbody.angularVelocity.z / spinner.rigidbody.maxAngularVelocity);
			}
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
