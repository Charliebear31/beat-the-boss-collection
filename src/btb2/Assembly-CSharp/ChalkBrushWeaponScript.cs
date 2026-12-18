using System.Collections;
using UnityEngine;

public class ChalkBrushWeaponScript : FPSWeaponScript
{
	public float scaleMultiplier = 1f;

	public float rndForceMultiplier = 100f;

	public float moreTorqueMultiplier = 0.5f;

	public GameObject BrushPS;

	protected bool doneMoveTo;

	protected bool hitTheFloor;

	protected bool firstStayHit;

	protected override void Start()
	{
		if (GameModel.instance.serverVars.isInReview && (woundID == WoundID.Cut || woundID == WoundID.Bruise || woundID == WoundID.Swollen))
		{
			woundID = WoundID.None;
		}
		GHTool.PlaySound(creationSounds, base.transform.position);
		Vector3 localScale = base.transform.localScale * scaleMultiplier;
		base.transform.localScale = localScale;
		doneMoveTo = false;
		hitTheFloor = false;
		firstStayHit = true;
		base.gameObject.collider.enabled = false;
		GHTool.ScaleTo(base.gameObject, base.transform.localScale / scaleMultiplier, 0.5f);
		StartCoroutine(DelayAddTorqueAndForce(0.5f));
		StartCoroutine("DelayDropOff", 25f);
	}

	protected IEnumerator DelayAddTorqueAndForce(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		GHTool.PlaySound(collideWallSounds, base.transform.position);
		base.gameObject.collider.enabled = true;
		doneMoveTo = true;
		PlayScene.instance.InstantiateManagedGO(BrushPS, base.transform.position, Quaternion.identity);
		Vector3 moreTorgue = base.rigidbody.angularVelocity.normalized * moreTorqueMultiplier;
		base.rigidbody.AddTorque(moreTorgue);
		Vector3 rndForce = new Vector3((Random.value - 0.5f) / 2f, 3f, 0f);
		base.rigidbody.AddForce(rndForce * rndForceMultiplier);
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
			hitTheFloor = true;
			if (attachRemain && remainsOnHitPrefab != null)
			{
				GameObject gameObject = Object.Instantiate(remainsOnHitPrefab, base.transform.position, Quaternion.identity) as GameObject;
				Vector3 point = iCollision.contacts[0].point;
				point.z -= 0.0001f;
				gameObject.transform.position = point;
				gameObject.transform.parent = iCollision.gameObject.transform;
			}
			DoExplosion(iCollision.contacts[0].point);
			SendBossDamage(iCollision);
			hitTheFloor = true;
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective6).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective6);
			}
		}
	}

	protected void OnCollisionStay(Collision iCollision)
	{
		if (!doneMoveTo || hitTheFloor)
		{
			return;
		}
		firstStayHit = false;
		if (iCollision.gameObject.name == "BottomWall")
		{
			hitTheFloor = true;
		}
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (attachRemain && remainsOnHitPrefab != null)
			{
				GameObject gameObject = Object.Instantiate(remainsOnHitPrefab, base.transform.position, Quaternion.identity) as GameObject;
				Vector3 point = iCollision.contacts[0].point;
				point.z -= 0.0001f;
				gameObject.transform.position = point;
				gameObject.transform.parent = iCollision.gameObject.transform;
			}
			DoExplosion(iCollision.contacts[0].point);
			SendBossDamage(iCollision);
			hitTheFloor = true;
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective6).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective6);
			}
		}
	}

	public override void DestroyWeapon()
	{
		StopCoroutine("DelayDropOff");
		StopCoroutine("DelayDestroy");
		base.DestroyWeapon();
	}

	protected IEnumerator DelayDropOff(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		Object.Destroy(base.collider);
		StartCoroutine("DelayDestroy", 2f);
	}

	protected IEnumerator DelayDestroy(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		DestroyWeapon();
	}
}
