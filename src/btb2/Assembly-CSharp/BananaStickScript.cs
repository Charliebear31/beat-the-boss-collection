using System.Collections;
using UnityEngine;

public class BananaStickScript : WeaponScript
{
	public float DestroyTimeOnBoss = 15f;

	private bool isAttached;

	protected override void Start()
	{
		base.Start();
		StartCoroutine(DestroyIfTooFarFromBoss(1f));
		if (Random.value > 0.5f)
		{
			Vector3 localScale = base.gameObject.transform.localScale;
			localScale.x = 0f - localScale.x;
			base.gameObject.transform.localScale = localScale;
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		base.OnCollisionEnter(collision);
		StabBoss(collision);
	}

	private void StabBoss(Collision collision)
	{
		ContactPoint contactPoint = collision.contacts[0];
		Vector3 normal = contactPoint.normal;
		normal.z = 0f;
		Quaternion rotation = Quaternion.FromToRotation(Vector3.up, -normal);
		Vector3 point = contactPoint.point;
		base.rigidbody.velocity = Vector3.zero;
		StopAllCoroutines();
		ResetDestroyTimer(DestroyTimeOnBoss);
		point.z = -0.54f;
		Object.Destroy(base.collider);
		Object.Destroy(base.rigidbody);
		base.transform.position = point;
		base.transform.rotation = rotation;
		base.transform.parent = collision.transform;
		isAttached = true;
	}

	private IEnumerator DestroyIfTooFarFromBoss(float sleep)
	{
		yield return new WaitForSeconds(sleep);
		if (!isAttached)
		{
			DestroyWeapon();
		}
	}
}
