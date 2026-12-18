using System.Collections;
using UnityEngine;

public class BrokenLightBulbWeaponScript : ShardMakerWeaponScript
{
	public bool aimForBody = true;

	public bool useRotationAction = true;

	public float minDistanceAwayToRotate = 0.3f;

	public AudioClip stuckToBossSound;

	public float stabDelay = 1f;

	public float breakDelay = 10f;

	protected GameObject bossHead;

	protected GameObject stabbedBodyPart;

	protected override void Start()
	{
		base.Start();
		bossHead = PlayScene.instance.GetBoss().head.gameObject;
	}

	public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		base.WeaponAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
		if (iTouchType == TouchType.OnMoved)
		{
			Vector3 forward = ((!aimForBody) ? bossHead.transform.position : (bossHead.transform.position - new Vector3(0f, 0.4f, 0f))) - base.transform.position;
			Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			if (forward.sqrMagnitude > minDistanceAwayToRotate && useRotationAction)
			{
				base.transform.rotation = rotation;
			}
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		float sqrMagnitude = iCollision.relativeVelocity.sqrMagnitude;
		if (iCollision.gameObject.tag == "BodyPart" && sqrMagnitude >= velocityToExplode)
		{
			if (stuckToBossSound != null)
			{
				GHTool.PlaySound(stuckToBossSound, base.transform.position);
			}
			StabBoss(iCollision);
		}
		else
		{
			base.OnCollisionEnter(iCollision);
		}
	}

	private void StabBoss(Collision collision)
	{
		ContactPoint contactPoint = collision.contacts[0];
		Vector3 point = contactPoint.point;
		base.rigidbody.velocity = Vector3.zero;
		Vector3 normal = contactPoint.normal;
		normal.z = 0f;
		Quaternion rotation = Quaternion.FromToRotation(Vector3.up, -normal);
		point.z = -0.54f;
		Object.Destroy(base.collider);
		Object.Destroy(base.rigidbody);
		base.transform.position = point;
		base.transform.rotation = rotation;
		base.transform.parent = collision.transform;
		stabbedBodyPart = collision.gameObject;
		StartCoroutine(DelayCheckDistance(stabDelay));
	}

	protected IEnumerator DelayDestroy(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		SetIsExploded(e: true);
		DoExplosion(explosionPS[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.transform.position);
		DestroyWeapon();
	}

	protected IEnumerator DelayCheckDistance(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		Collider[] colliders = Physics.OverlapSphere(base.transform.position, 0.05f);
		bool needToDestroy = true;
		Collider[] array = colliders;
		foreach (Collider oneCollider in array)
		{
			if ((bool)oneCollider && oneCollider.gameObject == stabbedBodyPart)
			{
				needToDestroy = false;
			}
		}
		if (needToDestroy)
		{
			SetIsExploded(e: true);
			DoExplosion(explosionPS[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.transform.position);
			DestroyWeapon();
		}
		else
		{
			StartCoroutine(DelayDestroy(breakDelay));
		}
	}
}
