using System;
using System.Collections;
using UnityEngine;

public class PopBottlesWeaponScript : ShardMakerWeaponScript
{
	public AudioClip popBottleFire;

	public float shakeThreshold;

	public float maxShake;

	protected float shakeLvl;

	protected bool isShaken;

	public float forceMultiplier = 10f;

	public float popUpMultiplier = 10f;

	public float spinMultiplier = 10f;

	public float fizzingLimit = 20f;

	protected float firstX;

	protected float secondX;

	protected float firstY;

	protected float secondY;

	protected float bottlesMass;

	public GameObject liquid;

	protected GameObject liquidGO;

	protected ParticleEmitter liquidPE;

	protected Transform bossTran;

	protected float deltaHomingForce;

	protected override void Start()
	{
		base.Start();
		bossTran = PlayScene.instance.GetBoss().body.gameObject.transform;
		bottlesMass = base.rigidbody.mass;
		deltaHomingForce = forceMultiplier * bottlesMass;
		Vector3 position = base.rigidbody.position;
		position.y += 0.23f;
		base.transform.eulerAngles = Vector3.zero;
		liquidGO = PlayScene.instance.InstantiateManagedGO(liquid, position, base.rigidbody.rotation);
		liquidGO.transform.parent = base.transform;
		liquidPE = liquidGO.GetComponent<ParticleEmitter>();
		liquidPE.enabled = false;
	}

	public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		base.WeaponAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
		if (iTouchType == TouchType.OnBegan)
		{
			firstX = base.rigidbody.position.x;
			firstY = base.rigidbody.position.y;
			StopCoroutine("DelayFly");
		}
		if (iTouchType == TouchType.OnEnded && isShaken)
		{
			FlyToRotation();
		}
		if (iTouchType != TouchType.OnMoved)
		{
			return;
		}
		secondX = base.rigidbody.position.x;
		secondY = base.rigidbody.position.y;
		float f = secondX - firstX;
		float f2 = secondY - firstY;
		if (Mathf.Abs(f) > shakeThreshold || Mathf.Abs(f2) > shakeThreshold)
		{
			shakeLvl += 1f;
		}
		if (shakeLvl > maxShake && !isShaken)
		{
			SetShaken(shaken: true);
		}
		if (isShaken && Mathf.Abs(base.rigidbody.angularVelocity.z) < 10f)
		{
			if (base.rigidbody.angularVelocity.z >= 0f)
			{
				base.rigidbody.AddTorque(0f, 0f, spinMultiplier * base.rigidbody.mass);
			}
			else
			{
				base.rigidbody.AddTorque(0f, 0f, -1f * spinMultiplier * base.rigidbody.mass);
			}
		}
		firstX = secondX;
		firstY = secondY;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		if (iCollision.gameObject.name.Length < 9)
		{
			return;
		}
		if (iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			float sqrMagnitude = iCollision.relativeVelocity.sqrMagnitude;
			if (sqrMagnitude > fizzingLimit)
			{
				SetShaken(shaken: true);
			}
			if (isShaken)
			{
				PopUpBottle();
			}
		}
		else
		{
			if (!(iCollision.gameObject.GetComponent<WeaponScript>() != null) || iCollision.gameObject.GetComponent<WeaponScript>().weaponID != weaponID)
			{
				return;
			}
			GHTool.PlaySound(collideWallSounds, iCollision.transform.position);
			if ((double)UnityEngine.Random.value > 0.6)
			{
				if (!isShaken)
				{
					SetShaken(shaken: true);
				}
				FlyToRotation();
			}
		}
	}

	private void FlyToBoss()
	{
		base.rigidbody.AddForce((bossTran.position - base.transform.position).normalized * deltaHomingForce, ForceMode.Force);
	}

	private void RotateToBoss(float duration)
	{
		Vector3 forward = bossTran.position - base.transform.position;
		Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, 1f));
		rotation.x = 0f;
		rotation.y = 0f;
		if (duration == 0f)
		{
			base.transform.rotation = rotation;
		}
		else
		{
			GHTool.RotateTo(base.gameObject, rotation.eulerAngles, duration);
		}
	}

	protected IEnumerator DelayFly(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		FlyToBoss();
	}

	protected void PopUpBottle()
	{
		base.rigidbody.AddForce(Vector3.up * popUpMultiplier * base.rigidbody.mass);
		if (base.rigidbody.angularVelocity.z > 0f)
		{
			base.rigidbody.AddTorque(Vector3.right * spinMultiplier * base.rigidbody.mass);
		}
		else
		{
			base.rigidbody.AddTorque(Vector3.left * spinMultiplier * base.rigidbody.mass);
		}
	}

	protected void FlyToRotation()
	{
		float num = 1f;
		float num2 = -1f;
		float num3 = base.transform.rotation.eulerAngles.z;
		if (num3 > 90f && num3 < 270f)
		{
			num2 = 1f;
		}
		if (num3 > 180f)
		{
			num3 -= 180f;
			num = -1f;
		}
		if (num3 > 90f)
		{
			num3 = 180f - num3;
		}
		float f = (float)Math.PI / 180f * num3;
		Vector3 vector = new Vector3(num * Mathf.Sin(f), num2 * Mathf.Cos(f), 0f);
		GHTool.PlaySound(popBottleFire, base.transform.position);
		base.rigidbody.AddForce(vector * forceMultiplier * bottlesMass, ForceMode.Force);
	}

	protected void SetShaken(bool shaken)
	{
		if (shaken)
		{
			isShaken = true;
			liquidPE.enabled = true;
			PopUpBottle();
		}
		else
		{
			isShaken = false;
			liquidPE.enabled = false;
		}
	}
}
