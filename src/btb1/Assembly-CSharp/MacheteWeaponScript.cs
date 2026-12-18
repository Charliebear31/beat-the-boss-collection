using System.Collections;
using UnityEngine;

public class MacheteWeaponScript : ButcherKnifeWeaponScript
{
	private bool canStab = true;

	protected override void OnCollisionEnter(Collision collision)
	{
		if ((explosionCount >= maximumExplosionTimes && maximumExplosionTimes != -1) || !(explosionCoolDownTimer <= 0f))
		{
			return;
		}
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (!(sqrMagnitude >= velocityToExplode))
		{
			return;
		}
		if (collision.gameObject.tag == "BodyPart")
		{
			bool flag = true;
			Vector3 iPosition = Vector3.zero;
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
					iPosition = contactPoint.point;
				}
			}
			if (flag)
			{
				if (dragger.isBeingDragged)
				{
					SendBossDamage(collision);
				}
				else
				{
					BodyPart component = collision.gameObject.GetComponent<BodyPart>();
					new MessageAttackBoss(component, damage[currentLevel], weaponType, woundType, coinsPerHit[currentLevel] * 0.4f, criticalMultiplier);
				}
				GHUtility.PlaySound(collideBossSounds, base.transform.position);
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, iPosition);
				explosionCount++;
				hitCount++;
				int num = (int)(Random.value * 100f);
				if (hitCount == 3)
				{
					AddBlood();
					hitCount = 0;
				}
				else if (hitCount == 2 && num < 30)
				{
					AddBlood();
				}
				else if (hitCount == 1 && num < 10)
				{
					AddBlood();
				}
				if (canStab)
				{
					FixedJoint fixedJoint = base.gameObject.AddComponent<FixedJoint>();
					fixedJoint.breakForce = 500f;
					fixedJoint.connectedBody = collision.rigidbody;
					canStab = false;
					StartCoroutine(RemoveJointSoon(fixedJoint));
					StartCoroutine(CanStabAgainSoon());
				}
			}
			else
			{
				GHUtility.PlaySound(Sound.soundMetalHit1);
			}
		}
		else
		{
			GHUtility.PlaySound(Sound.soundMetalHit1);
		}
		explosionCoolDownTimer = explosionCoolDown;
	}

	private IEnumerator RemoveJointSoon(FixedJoint iJoint)
	{
		yield return new WaitForSeconds(5f);
		if (iJoint != null)
		{
			Object.Destroy(iJoint);
		}
	}

	private IEnumerator CanStabAgainSoon()
	{
		yield return new WaitForSeconds(1f);
		canStab = true;
	}
}
