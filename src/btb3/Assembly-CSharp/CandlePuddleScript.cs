using System.Collections;
using UnityEngine;

public class CandlePuddleScript : WeaponScript
{
	protected override void Start()
	{
		base.transform.localScale = Vector3.one * 0.1f;
		GHTool.ScaleTo(base.gameObject, Vector3.one, 1f);
		StartCoroutine(DestroyAnim());
	}

	protected IEnumerator DestroyAnim()
	{
		yield return new WaitForSeconds(destroyTime);
		GHTool.ScaleTo(base.gameObject, Vector3.one * 0.01f, 1f);
		yield return new WaitForSeconds(1f);
		DestroyWeapon();
	}

	protected void OnTriggerEnter(Collider iCollider)
	{
		float num = 1f;
		if (PlayScene.instance.GetBoss().body.GetComponent<Rigidbody>().angularVelocity.z < 0f)
		{
			num = -1f;
		}
		PlayScene.instance.GetBoss().body.GetComponent<Rigidbody>().AddTorque(num * Vector3.forward * explosionTorque);
		PlayScene.instance.GetBoss().body.GetComponent<Rigidbody>().AddForce(Vector3.up * explosionForce, ForceMode.Acceleration);
		SendBossDamage(iCollider);
	}
}
