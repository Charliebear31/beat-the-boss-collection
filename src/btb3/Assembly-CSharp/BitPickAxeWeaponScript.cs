using System;
using UnityEngine;

public class BitPickAxeWeaponScript : HandAxeWeaponScript
{
	public GameObject CubeRemains;

	public GameObject EjectParticle;

	protected float blockShellPopForce = 100f;

	protected float flipScale = 1f;

	protected override void OnCollisionEnter(Collision collision)
	{
		if (hasCollidedBoss || !(base.gameObject.GetComponent<Rigidbody>().velocity.sqrMagnitude >= hitBossVelocitySquare))
		{
			return;
		}
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (!(sqrMagnitude >= hitBossVelocitySquare) || !(collision.gameObject.tag == "BodyPart"))
		{
			return;
		}
		if (!PlayScene.instance.GetBoss().IsBossDead())
		{
			PopBlock(EjectParticle.transform.position);
		}
		hasCollidedBoss = true;
		StopCoroutine("RunHitCoolDownTimer");
		StartCoroutine("RunHitCoolDownTimer");
		if (!GameModel.IsRatedR() || !PlayScene.instance.GetBoss().IsBossDead())
		{
		}
		bool flag = true;
		Vector3 zero = Vector3.zero;
		ContactPoint[] contacts = collision.contacts;
		for (int i = 0; i < contacts.Length; i++)
		{
			ContactPoint contactPoint = contacts[i];
			if (contactPoint.thisCollider.name == "NoCut")
			{
				flag = false;
			}
			else
			{
				zero = contactPoint.point;
			}
		}
		if (flag)
		{
			SendBossMeleeDamage(collision, dragScript.isBeingDragged);
			if (collideBossSounds != null)
			{
				SoundManager.instance.PlaySound(collideBossSounds, base.transform.position);
			}
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, collision.transform.position);
			hitCount++;
			int num = (int)(UnityEngine.Random.value * 100f);
			if (hitCount == 3)
			{
				hitCount = 0;
			}
			else if ((hitCount != 2 || num >= 30) && hitCount == 1 && num >= 10)
			{
			}
		}
	}

	public void PopBlock(Vector3 launcherPosition)
	{
		if (GameModel.instance.CanDoBlood())
		{
			float z = theTransform.rotation.eulerAngles.z;
			float f = z * (float)Math.PI / 180f;
			float x = Mathf.Cos(f) * (0f - flipScale) + UnityEngine.Random.Range(-0.2f, 0.2f);
			float y = Mathf.Sin(f) * (0f - flipScale) + UnityEngine.Random.Range(-0.2f, 0.2f);
			Vector3 vector = new Vector3(x, y, 0f);
			Vector3 position = launcherPosition;
			position.z = -0.541f;
			for (int i = -2; i <= -1; i++)
			{
				GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(CubeRemains, isPermanent: false);
				gameObject.transform.position = position;
				gameObject.transform.Rotate(0f, 0f, z);
				gameObject.GetComponent<Rigidbody>().AddForce(vector * blockShellPopForce * gameObject.GetComponent<Rigidbody>().mass);
				gameObject.transform.parent = theTransform;
				gameObject.GetComponent<Rigidbody>().AddRelativeForce(new Vector3(0f, i, 0f) * Mathf.Abs(blockShellPopForce));
				gameObject.transform.parent = null;
			}
		}
	}
}
