using System.Collections;
using UnityEngine;

public class ShurikenSlashWeaponScript : SlashWeaponScript
{
	public float spinSpeed = 0.5f;

	public float hitCooldown = 1f;

	protected bool isCoolingDown;

	public float pushForce = 1f;

	private GameObject explosionOnBoss;

	protected override void Start()
	{
		base.Start();
		isCoolingDown = false;
		explosionOnBoss = GetExplosionPrefabOnBoss();
	}

	protected override void Update()
	{
		base.Update();
		Vector3 angularVelocity = default(Vector3);
		angularVelocity.z = spinSpeed;
		base.rigidbody.angularVelocity = angularVelocity;
	}

	protected new void OnTriggerEnter(Collider iCollision)
	{
		if (isCoolingDown)
		{
			return;
		}
		Transform transform = iCollision.transform;
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			Vector3 vector = iCollision.gameObject.transform.position - base.transform.position;
			vector.z = 0f;
			vector = vector.normalized * 10f;
			vector *= pushForce;
			iCollision.gameObject.rigidbody.AddForce(vector);
			isCoolingDown = true;
			StartCoroutine(CollideCooldown());
			SendBossDamage(iCollision);
			if (explosionOnBoss != null)
			{
				PlayScene.instance.InstantiateManagedGO(explosionOnBoss, base.transform.position, Quaternion.identity);
			}
		}
	}

	protected void OnTriggerStay(Collider iCollision)
	{
		OnTriggerEnter(iCollision);
	}

	protected IEnumerator CollideCooldown()
	{
		yield return new WaitForSeconds(hitCooldown);
		isCoolingDown = false;
	}
}
