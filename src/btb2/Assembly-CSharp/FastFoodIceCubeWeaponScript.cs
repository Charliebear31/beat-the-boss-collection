using System.Collections;
using UnityEngine;

public class FastFoodIceCubeWeaponScript : WeaponScript
{
	protected bool hasHitFloor;

	public float hitCoolDown = 0.4f;

	public override void DestroyWeapon()
	{
		StartCoroutine(destroyAnim(0.5f));
	}

	protected IEnumerator destroyAnim(float timeToDestroy)
	{
		GameObject destroyps = Object.Instantiate(destroyPSPrefab, base.transform.position + Vector3.back * 0.02f, Quaternion.identity) as GameObject;
		destroyps.transform.parent = base.transform;
		yield return new WaitForSeconds(0.1f);
		GHTool.ScaleTo(base.gameObject, Vector3.right * 0.5f, timeToDestroy);
		yield return new WaitForSeconds(timeToDestroy);
		base.DestroyWeapon();
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			GHTool.PlaySound(collideWallSounds, base.transform.position);
		}
		if (!hasHitFloor)
		{
			if (!(iCollision.gameObject.tag == GHConst.TAG_BODY_PART))
			{
				hasHitFloor = true;
			}
			else if (!hasCollided)
			{
				SendBossDamage(iCollision);
				hasCollided = true;
				StartCoroutine(hitCoolDownTimer());
			}
		}
		else if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollided)
		{
			hasCollided = true;
			SendBossDamage(iCollision);
			float num = 1f;
			if (PlayScene.instance.GetBoss().body.rigidbody.angularVelocity.z < 0f)
			{
				num = -1f;
			}
			PlayScene.instance.GetBoss().body.rigidbody.AddTorque(num * Vector3.forward * explosionTorque);
			PlayScene.instance.GetBoss().body.rigidbody.AddForce(Vector3.up * explosionForce, ForceMode.Acceleration);
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective15).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective15);
			}
			if (Random.value > 0.5f)
			{
				StartCoroutine(addDownForce());
			}
			DestroyWeapon();
		}
	}

	protected IEnumerator addDownForce()
	{
		yield return new WaitForSeconds(0.5f);
		float direction = 1f;
		if (PlayScene.instance.GetBoss().body.rigidbody.angularVelocity.z < 0f)
		{
			direction = -1f;
		}
		PlayScene.instance.GetBoss().body.rigidbody.AddTorque(direction * Vector3.forward * explosionTorque);
		PlayScene.instance.GetBoss().head.rigidbody.AddForce(-1f * Vector3.up * explosionForce, ForceMode.Acceleration);
	}

	protected IEnumerator hitCoolDownTimer()
	{
		yield return new WaitForSeconds(hitCoolDown);
		hasCollided = false;
	}
}
