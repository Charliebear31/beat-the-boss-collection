using System.Collections;
using UnityEngine;

public class FootBallWeaponScript : FoodWeaponScript
{
	public int maxHitCount = 3;

	protected int hitCount;

	private bool stillSpinning;

	private bool hasHitGround;

	private bool doneDamage;

	protected override void Start()
	{
		base.Start();
		hasCollided = false;
		StartCoroutine("DelayStartDestroy", 15f);
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (collision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
			if (sqrMagnitude >= velocityToExplode)
			{
				if (!hasHitGround && Random.value < 0.2f)
				{
					if (!doneDamage)
					{
						SendBossDamage(collision, iCanSetExpression: false);
						doneDamage = true;
					}
					if (collision.gameObject.name != "head" && Random.value < 0.5f)
					{
						PlayScene.instance.GetCurrentBoss().PlayBossKickInTheNutsAction(0.7f);
						GHTool.PlaySound(collideBossSounds, base.transform.position);
					}
					else
					{
						PlayScene.instance.GetCurrentBoss().PlayDumbAction();
					}
				}
				else
				{
					if (!doneDamage)
					{
						SendBossDamage(collision);
						doneDamage = true;
					}
					GHTool.PlaySound(collideBossSounds, base.transform.position);
				}
				if (!hasHitGround)
				{
					DoExplosion(base.transform.position);
				}
				hitCount++;
				if (hitCount >= maxHitCount)
				{
					StopCoroutine("DelayStartDestroy");
					StartCoroutine(DelayDestroy(2f));
					Object.Destroy(base.collider);
				}
			}
		}
		else
		{
			GHTool.PlaySound(collideWallSounds, base.transform.position);
		}
		if (collision.gameObject.tag == GHConst.TAG_WALL && Mathf.Abs(base.rigidbody.angularVelocity.y) > 20f)
		{
			stillSpinning = true;
			StopCoroutine("Spinning");
			StartCoroutine("Spinning");
		}
		hasHitGround = true;
	}

	protected void OnCollisionStay(Collision iCollision)
	{
		if (iCollision.gameObject.tag == GHConst.TAG_WALL && Mathf.Abs(base.rigidbody.angularVelocity.y) < 20f)
		{
			stillSpinning = false;
			StopCoroutine("Spinning");
		}
	}

	protected void OnCollisionExit(Collision iCollision)
	{
		if (iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			stillSpinning = false;
			StopCoroutine("Spinning");
		}
	}

	protected IEnumerator Spinning()
	{
		yield return new WaitForSeconds(10f);
		if (Mathf.Abs(base.rigidbody.angularVelocity.y) > 20f && stillSpinning)
		{
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective66).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective66);
			}
		}
		else
		{
			MonoBehaviour.print("NOT Complete");
		}
	}

	protected IEnumerator DelayStartDestroy(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		StartCoroutine(DelayDestroy(2f));
		Object.Destroy(base.collider);
	}

	protected IEnumerator DelayDestroy(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		DestroyWeapon();
	}
}
