using System.Collections;
using UnityEngine;

public class NeedleGunWeaponScript : ArrowWeaponScript
{
	public GameObject needleExplosionPrefab;

	public float[] needleDamageMultiplier = new float[2];

	protected override void Start()
	{
		base.Start();
		hasAttached = false;
		boss = PlayScene.instance.GetBoss();
		initialRotation = theTransform.rotation;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (!hasAttached)
		{
			hasAttached = true;
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART || iCollision.gameObject.tag == GHConst.TAG_WALL)
			{
				Object.Destroy(base.rigidbody);
				Object.Destroy(base.collider);
				theTransform.parent = iCollision.transform;
				Vector3 localPosition = theTransform.localPosition;
				localPosition.z = 0.03f;
				theTransform.localPosition = localPosition;
				theTransform.rotation = initialRotation;
				base.gameObject.collider.enabled = false;
				StartCoroutine(WaitAndExplode(iCollision, 3));
			}
		}
	}

	protected IEnumerator WaitAndExplode(Collision iCollision, int delay)
	{
		yield return new WaitForSeconds(delay);
		if (needleExplosionPrefab != null)
		{
			DoExplosion(needleExplosionPrefab, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
		}
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			SendBossDamage(iCollision, 1f, needleDamageMultiplier[base.weaponLevelInInt], iCanSetExpression: false);
		}
		DestroyWeapon();
	}
}
