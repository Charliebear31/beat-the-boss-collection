using System.Collections;
using UnityEngine;

public class FPSWeaponScript : WeaponScript
{
	public bool mirrorScale;

	public float flyDuration = 0.2f;

	public float initialScale = 1f;

	public float finalScale = 0.2f;

	protected GameObject objectToAttack;

	public GameObject remainsOnHitPrefab;

	protected GameObject currentRemain;

	public bool attachRemain = true;

	public bool destroyThisOnHit = true;

	public Vector3 targetPosition = Vector3.zero;

	protected Vector3 startingPos = Vector3.zero;

	public override void InitWeaponScript(GameObject iTouchedGO, Vector3 iWeaponPosition, WeaponLevel iWeaponLevel)
	{
		base.InitWeaponScript(iTouchedGO, iWeaponPosition, iWeaponLevel);
		targetPosition = iWeaponPosition;
		targetPosition.z = base.transform.position.z;
	}

	protected override void Start()
	{
		base.Start();
		StartCoroutine(LaunchAndAttack());
	}

	protected virtual IEnumerator LaunchAndAttack()
	{
		Transform mainCamT = PlayScene.instance.mainCamera.transform;
		if (!mirrorScale || targetPosition.x < mainCamT.position.x)
		{
			GHTool.ScaleTo(base.gameObject, new Vector3(initialScale, initialScale, initialScale), 0f);
		}
		else
		{
			GHTool.ScaleTo(base.gameObject, new Vector3(0f - initialScale, initialScale, initialScale), 0f);
		}
		yield return new WaitForSeconds(0.016666f);
		if (!mirrorScale || targetPosition.x < mainCamT.position.x)
		{
			GHTool.ScaleTo(base.gameObject, new Vector3(finalScale, finalScale, finalScale), flyDuration - 0.016666f);
		}
		else
		{
			GHTool.ScaleTo(base.gameObject, new Vector3(0f - finalScale, finalScale, finalScale), flyDuration - 0.016666f);
		}
		startingPos = theTransform.position;
		GHTool.MoveTo(base.gameObject, targetPosition, flyDuration);
		yield return new WaitForSeconds(flyDuration);
		AttackObject(objectToAttack);
	}

	public virtual void AttackOnObject(GameObject iAttackObject)
	{
		objectToAttack = iAttackObject;
	}

	protected virtual void AttackObject(GameObject iAttachToObject)
	{
		GameObject iExplosionPrefab = null;
		if (!(iAttachToObject == null))
		{
			if (iAttachToObject.tag == GHConst.TAG_BODY_PART)
			{
				SendBossDamage(iAttachToObject.GetComponent<BodyPart>());
				GHTool.PlaySound(collideBossSounds, base.transform.position);
				targetPosition.z = iAttachToObject.transform.position.z - 0.08f;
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
		DoExplosion(iExplosionPrefab, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
		if (destroyThisOnHit)
		{
			DestroyWeapon();
		}
		else if (iAttachToObject != null)
		{
			targetPosition.z = iAttachToObject.transform.position.z - 0.01f;
			base.transform.position = targetPosition;
			base.transform.parent = iAttachToObject.transform;
		}
	}
}
