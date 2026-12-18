using System.Collections;
using UnityEngine;

public class CaltropsWeaponScript : WeaponScript
{
	public float StickRatio = 0.7f;

	public AudioClip[] onCollideSame;

	protected GameObject stabbedBodyPart;

	private bool destroiedDelegateAlreadyCalled;

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (!(iCollision.relativeVelocity.sqrMagnitude > 1f))
		{
			return;
		}
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			SendBossDamage(iCollision);
			DoExplosion(explosionPSOnBossPrefab[Random.Range(0, explosionPSOnBossPrefab.Length)], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollision.transform.position);
			if (Random.value > StickRatio)
			{
				stabbedBodyPart = iCollision.gameObject;
				if (!LetGo())
				{
					Object.Destroy(base.collider);
					Object.Destroy(base.rigidbody);
					Vector3 point = iCollision.contacts[0].point;
					point.z = -0.54f;
					base.transform.position = point;
					base.transform.parent = iCollision.transform;
					isDestroied = true;
					if (destroyWeaponDelegate != null)
					{
						destroiedDelegateAlreadyCalled = true;
						destroyWeaponDelegate(this);
					}
					StartCoroutine(destroyRemains());
				}
			}
		}
		if (iCollision.gameObject.GetComponent<WeaponScript>() != null && iCollision.gameObject.GetComponent<WeaponScript>().weaponID == base.gameObject.GetComponent<WeaponScript>().weaponID && onCollideSame != null)
		{
			GHTool.PlaySound(onCollideSame, base.transform.position);
		}
	}

	protected override void OnDestroy()
	{
		if (!destroiedDelegateAlreadyCalled && destroyWeaponDelegate != null)
		{
			destroyWeaponDelegate(this);
		}
	}

	protected override void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		base.DoExplosion(iExplosionPrefab, iForce, iTorque, iRadius, iUpwardMult, iPosition);
	}

	protected bool LetGo()
	{
		Collider[] array = Physics.OverlapSphere(base.transform.position, 0.01f);
		bool result = true;
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if ((bool)collider && collider.gameObject == stabbedBodyPart)
			{
				result = false;
			}
		}
		return result;
	}

	private IEnumerator destroyRemains()
	{
		yield return new WaitForSeconds(destroyTime);
		Object.Destroy(base.gameObject);
	}
}
