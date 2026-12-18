using System.Collections;
using UnityEngine;

public class VampireStakeWeaponScript : ArrowWeaponScript
{
	public GameObject ArrowImage;

	public string HalfBloodyImage;

	public string BloodyImage;

	public float chanceToStuckToBoss = 0.5f;

	public GameObject BrainChunks;

	private bool hasDamagedBoss;

	private int enteredBoss;

	private bool willSpurtChunk;

	protected override void Start()
	{
		base.Start();
		if (Random.value < chanceToStuckToBoss)
		{
			willAttachToBoss = true;
		}
	}

	protected void OnTriggerEnter(Collider iCollider)
	{
		if (!hasCollided)
		{
			GameObject iExplosionPrefab = null;
			if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasDamagedBoss)
			{
				iExplosionPrefab = GetExplosionPrefabOnBoss();
				GHTool.PlaySound(collideBossSounds, iCollider.transform.position);
				SendBossDamage(iCollider);
				if (!willAttachToBoss)
				{
					hasCollided = false;
				}
				hasDamagedBoss = true;
				hasCollided = true;
			}
			else if (iCollider.gameObject.tag == GHConst.TAG_WALL || doWallExplosionOnOthers)
			{
				iExplosionPrefab = GetExplosionPrefabOnWall();
				GHTool.PlaySound(collideWallSounds, iCollider.transform.position);
				hasCollided = true;
			}
			DoExplosion(iExplosionPrefab, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			if (remainPrefabs.Length > 0)
			{
				CreateRemains(iCollider.gameObject, iCollider.transform.position, remainPrefabs[0]);
			}
		}
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			enteredBoss++;
			if (!hasAttached && willAttachToBoss)
			{
				hasAttached = true;
				hasStabbedBoss = true;
				hasCollided = true;
				GHTool.SwitchImageTo(ArrowImage, HalfBloodyImage);
			}
			else if (GameModel.IsRatedR())
			{
				willSpurtChunk = true;
			}
		}
		else if ((iCollider.gameObject.tag == GHConst.TAG_WALL || doWallExplosionOnOthers) && !hasAttached && willAttachToWall && canCollideWall)
		{
			hasAttached = true;
			if (hasDamagedBoss)
			{
				if (GameModel.IsRatedR())
				{
					GHTool.SwitchImageTo(ArrowImage, BloodyImage);
				}
				else
				{
					GHTool.SwitchImageTo(ArrowImage, HalfBloodyImage);
				}
			}
		}
		if (hasAttached)
		{
			if (iCollider.gameObject.name == "BottomWall")
			{
				StartCoroutine(attachStake(iCollider, 0.03f));
			}
			else
			{
				StartCoroutine(attachStake(iCollider, 0f));
			}
		}
		if (destroyAfterExplosion)
		{
			DestroyWeapon();
		}
	}

	private IEnumerator attachStake(Collider iCollider, float waitTime)
	{
		yield return new WaitForSeconds(waitTime);
		Object.Destroy(base.gameObject.rigidbody);
		theTransform.parent = iCollider.gameObject.transform;
		Vector3 newTransformPos = theTransform.localPosition;
		if (weaponInFrontOfBoss)
		{
			newTransformPos.z = -0.03f;
		}
		else
		{
			newTransformPos.z = 0.03f;
		}
		theTransform.localPosition = newTransformPos;
		if (destroyColliderAfterStabbed)
		{
			base.gameObject.collider.enabled = false;
		}
	}

	protected void OnTriggerExit(Collider iCollider)
	{
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (GameModel.IsRatedR())
			{
				GHTool.SwitchImageTo(ArrowImage, BloodyImage);
			}
			enteredBoss--;
			if (enteredBoss == 0)
			{
				GameObject explosionPrefabOnBoss = GetExplosionPrefabOnBoss();
				GHTool.PlaySound(collideBossSounds, iCollider.transform.position);
				DoExplosion(explosionPrefabOnBoss, 0f, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			}
			if (willSpurtChunk && BrainChunks != null)
			{
				StartCoroutine(spurtBrain(base.rigidbody.position, base.rigidbody.velocity, 0.15f));
			}
		}
	}

	private IEnumerator spurtBrain(Vector3 position, Vector3 velocity, float delay)
	{
		if (BrainChunks != null)
		{
			yield return new WaitForSeconds(delay);
			GameObject brainGO = PlayScene.instance.InstantiateManagedGO(BrainChunks, position, Quaternion.identity);
			if (Random.value < 0.5f)
			{
				GHTool.SwitchImageTo(brainGO, "MeatChunk2");
			}
			if (brainGO != null)
			{
				brainGO.rigidbody.AddForce(velocity * 0.4f, ForceMode.VelocityChange);
			}
		}
	}

	protected override void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		Vector3 iPosition2 = iPosition;
		if (explosionPSInFrontOfBoss)
		{
			iPosition2.z = -0.7f;
		}
		if (!GameModel.instance.serverVars.isInReview && !GameModel.instance.BelowLevelToHaveBlood() && iExplosionPrefab != null)
		{
			PlayScene.instance.InstantiateManagedGO(iExplosionPrefab, iPosition2, Quaternion.identity);
		}
		GHTool.PlaySound(explosionSounds, iPosition);
		AddForceAndTorque(iForce, iTorque, iRadius, iUpwardMult, iPosition);
	}

	protected new void AddForceAndTorque(float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		if (!(iForce > 0.1f) && !(iTorque > 0.1f))
		{
			return;
		}
		Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if (!(collider == null) && !collider.Equals(base.collider))
			{
				if (canDetonateOtherObject)
				{
					DetonateObject(collider.gameObject);
				}
				if (collider.rigidbody != null)
				{
					collider.rigidbody.AddTorque(0f, 0f, iTorque);
					collider.rigidbody.AddExplosionForce(iForce, iPosition, iRadius, iUpwardMult);
				}
			}
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		Transform transform = iCollision.transform;
		Debug.Log(iCollision.gameObject.name);
		base.OnCollisionEnter(iCollision);
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (!hasAttached && willAttachToBoss)
			{
				hasAttached = true;
				hasStabbedBoss = true;
			}
			if (!PlayScene.instance.IsBackWall(transform.position))
			{
			}
		}
		else if (iCollision.gameObject.tag == GHConst.TAG_WALL || doWallExplosionOnOthers)
		{
			if (!hasAttached && willAttachToWall && canCollideWall)
			{
				hasAttached = true;
			}
		}
		else if (!hasAttached && willAttachToWall && canCollideWall)
		{
			hasAttached = true;
		}
		if (hasAttached)
		{
			Object.Destroy(base.gameObject.rigidbody);
			theTransform.parent = iCollision.transform;
			Vector3 localPosition = theTransform.localPosition;
			if (weaponInFrontOfBoss)
			{
				localPosition.z = -0.03f;
			}
			else
			{
				localPosition.z = 0.03f;
			}
			theTransform.localPosition = localPosition;
			theTransform.rotation = initialRotation;
			if (destroyColliderAfterStabbed)
			{
				base.gameObject.collider.enabled = false;
			}
		}
		if (destroyAfterExplosion)
		{
			DestroyWeapon();
		}
	}
}
