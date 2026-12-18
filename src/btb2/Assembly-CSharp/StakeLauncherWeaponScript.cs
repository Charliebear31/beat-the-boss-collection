using System.Collections;
using UnityEngine;

public class StakeLauncherWeaponScript : FPSWeaponScript
{
	public float chanceToSkewer = 0.8f;

	public float chanceToTransferToLimbs = 0.2f;

	public float stickTime = 10f;

	public AudioClip stickSound;

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
	}

	protected override void AttackObject(GameObject iAttachToObject)
	{
		bool flag = Random.Range(0f, 1f) < chanceToSkewer;
		bool flag2 = Random.Range(0f, 1f) < chanceToTransferToLimbs;
		GameObject iExplosionPrefab = null;
		if (!(iAttachToObject == null))
		{
			if (iAttachToObject.tag == GHConst.TAG_BODY_PART)
			{
				bool flag3 = Random.Range(0, 100) < 50;
				if (iAttachToObject.name == "head" && flag && flag2)
				{
					Transform parent = iAttachToObject.transform.parent;
					iAttachToObject = ((!flag3) ? parent.FindChild("rightHand").gameObject : parent.FindChild("leftHand").gameObject);
				}
				else if (iAttachToObject.name == "body" && flag && flag2)
				{
					Transform parent2 = iAttachToObject.transform.parent;
					iAttachToObject = ((!flag3) ? parent2.FindChild("rightFoot").gameObject : parent2.FindChild("leftFoot").gameObject);
				}
				SendBossDamage(iAttachToObject.GetComponent<BodyPart>());
				GHTool.PlaySound(collideBossSounds, base.transform.position);
				targetPosition.z = -0.63f;
				iExplosionPrefab = GetExplosionPrefabOnBoss();
			}
			else
			{
				targetPosition.z = iAttachToObject.transform.position.z - 0.01f;
				GHTool.PlaySound(collideWallSounds, base.transform.position);
				iExplosionPrefab = GetExplosionPrefabOnWall();
			}
		}
		if (remainPrefabs != null && remainPrefabs.Length >= 1)
		{
			currentRemain = CreateRemains(iAttachToObject, theTransform.position, remainPrefabs[Random.Range(0, remainPrefabs.Length)]);
		}
		if (iAttachToObject != null)
		{
			if (iAttachToObject.tag == GHConst.TAG_BODY_PART)
			{
				if (iAttachToObject.name == "head" && flag)
				{
					DoExplosion(iExplosionPrefab, explosionForce * 2f, explosionTorque, explosionRadius, 12f, theTransform.position);
				}
				else
				{
					DoExplosion(iExplosionPrefab, explosionForce, explosionTorque, explosionRadius, 12f, theTransform.position);
				}
			}
			else
			{
				DoExplosion(iExplosionPrefab, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			}
		}
		if (destroyThisOnHit)
		{
			DestroyWeapon();
		}
		else if (iAttachToObject != null)
		{
			targetPosition.z = -0.63f;
			Vector3 position = iAttachToObject.transform.position;
			position.z = -0.63f;
			base.transform.position = targetPosition;
			base.transform.parent = iAttachToObject.transform;
			if (flag && iAttachToObject.tag == GHConst.TAG_BODY_PART)
			{
				if (iAttachToObject.tag == GHConst.TAG_BODY_PART)
				{
					base.transform.position = position;
				}
				StartCoroutine(StickToWall(iAttachToObject));
			}
		}
		else if (iAttachToObject == null)
		{
			DestroyWeapon();
		}
	}

	private IEnumerator StickToWall(GameObject iAttachToObject)
	{
		if (stickSound != null)
		{
			GHTool.PlaySound(stickSound, theTransform.position);
		}
		yield return new WaitForSeconds(0.1f);
		theTransform.parent = null;
		Quaternion rotation = Quaternion.LookRotation(new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, 1f));
		rotation.x = 0f;
		rotation.y = 0f;
		rotation.z = 0f;
		theTransform.rotation = rotation;
		DraggableObject draggedObj = iAttachToObject.GetComponent<DraggableObject>();
		if (!draggedObj.isBeingDragged)
		{
			draggedObj.touchBegan(theTransform.position);
			yield return new WaitForSeconds(stickTime);
			draggedObj.touchEnded(theTransform.position);
		}
		DestroyWeapon();
	}
}
