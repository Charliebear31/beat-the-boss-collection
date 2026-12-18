using System.Collections;
using UnityEngine;

public class BagOfBallsWeaponScript : FPSWeaponScript
{
	public float scaleMultiplier = 1f;

	public float rndForceMultiplier = 100f;

	public float moreTorqueMultiplier = 0.5f;

	public GameObject BrushPS;

	public float throwSpeed = 0.5f;

	public float throwForceX = 180f;

	public float throwForceY = 800f;

	public float throwBaseY = 700f;

	protected bool doneMoveTo;

	protected bool hitTheFloor;

	protected bool firstStayHit;

	protected float DestroyTime = 25f;

	protected Vector3 finalLocation;

	protected Vector3 startingScale;

	protected override void Start()
	{
		if (GameModel.instance.serverVars.isInReview && (woundID == WoundID.Cut || woundID == WoundID.Bruise || woundID == WoundID.Swollen))
		{
			woundID = WoundID.None;
		}
		doneMoveTo = false;
		hitTheFloor = false;
		firstStayHit = true;
		finalLocation = BagOfBallsWeaponManager.throwtowards;
		float num = (float)Random.Range(-1, 1) * 0.05f;
		finalLocation.z = -0.54f + num;
		Vector3 position = base.transform.position;
		position.z = -0.54f + num;
		base.transform.position = position;
		base.gameObject.collider.enabled = false;
		Vector3 force = finalLocation - base.transform.position;
		force.y /= 2f;
		force.x /= 1.5f;
		force.x *= throwForceX;
		force.y = Mathf.Abs(force.y) * throwForceY + throwBaseY;
		base.rigidbody.AddForce(force);
		StartCoroutine(DelayAddTorqueAndForce(throwSpeed));
		startingScale = base.transform.localScale;
		Vector3 localScale = base.transform.localScale * scaleMultiplier;
		base.transform.localScale = localScale;
		GHTool.ScaleTo(base.gameObject, startingScale, throwSpeed);
		Vector3 torque = new Vector3(Random.value * 100f, Random.value * 100f, Random.value * 100f);
		base.rigidbody.AddTorque(torque);
		GHTool.PlaySound(creationSounds, base.transform.position);
		StartCoroutine("DelayDropOff", DestroyTime);
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (!doneMoveTo || hitTheFloor)
		{
			return;
		}
		if (iCollision.gameObject.name == "BottomWall")
		{
			hitTheFloor = true;
		}
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (Random.value < 0.1f && !hitTheFloor)
			{
				SendBossDamage(iCollision, iCanSetExpression: false);
				PlayScene.instance.GetCurrentBoss().PlayDumbAction();
			}
			else
			{
				SendBossDamage(iCollision);
			}
			PlayScene.instance.InstantiateManagedGO(explosionPSOnBossPrefab[base.weaponLevelInInt], iCollision.contacts[0].point, Quaternion.identity);
			hitTheFloor = true;
		}
	}

	protected void OnCollisionStay(Collision iCollision)
	{
		if (doneMoveTo && !hitTheFloor)
		{
			firstStayHit = false;
			if (iCollision.gameObject.name == "BottomWall")
			{
				hitTheFloor = true;
			}
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				PlayScene.instance.InstantiateManagedGO(explosionPSOnBossPrefab[base.weaponLevelInInt], iCollision.contacts[0].point, Quaternion.identity);
				SendBossDamage(iCollision);
				hitTheFloor = true;
			}
		}
	}

	public override void DestroyWeapon()
	{
		StopCoroutine("DelayDropOff");
		StopCoroutine("DelayDestroy");
		base.DestroyWeapon();
	}

	protected IEnumerator DelayDestroy(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		DestroyWeapon();
	}

	protected IEnumerator DelayAddTorqueAndForce(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		GHTool.PlaySound(collideWallSounds, base.transform.position);
		base.gameObject.collider.enabled = true;
		doneMoveTo = true;
		Vector3 moreTorgue = base.rigidbody.angularVelocity.normalized * moreTorqueMultiplier;
		base.rigidbody.AddTorque(moreTorgue);
		Vector3 rndForce = new Vector3((Random.value - 0.5f) / 2f, 3f, 0f);
		base.rigidbody.AddForce(rndForce * rndForceMultiplier);
	}

	protected IEnumerator DelayDropOff(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		Object.Destroy(base.collider);
		StartCoroutine("DelayDestroy", 2f);
	}
}
