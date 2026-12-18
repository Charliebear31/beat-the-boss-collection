using System.Collections;
using UnityEngine;

public class BearTrapWeaponScript : WeaponScript
{
	private bool isClamped;

	public float holdTime = 3f;

	private FixedJoint theJoint;

	public GameObject weight;

	public AudioClip BearTrapSound;

	public GameObject mouse;

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (isClamped)
		{
			return;
		}
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (theJoint != null)
			{
				return;
			}
			tk2dSprite component = GetComponent<tk2dSprite>();
			int spriteIdByName = component.GetSpriteIdByName("BearTrap2");
			component.spriteId = spriteIdByName;
			theJoint = base.gameObject.AddComponent<FixedJoint>();
			theJoint.breakForce = 3500f;
			BodyPart component2 = iCollision.gameObject.GetComponent<BodyPart>();
			Vector3 position = base.transform.position;
			position.z = component2.transform.position.z;
			component2.gameObject.transform.position = position;
			theJoint.connectedBody = component2.gameObject.rigidbody;
			GHTool.PlaySound(BearTrapSound, base.transform.position, 0.5f);
			DoExplosion(explosionPSOnBossPrefab[Random.Range(0, explosionPSOnBossPrefab.Length - 1)], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.gameObject.transform.position);
			if (Random.value > 0.8f)
			{
				SendBossDamage(iCollision, iCanSetExpression: false);
				if (!PlayScene.instance.GetBoss().IsBossDead())
				{
					PlayScene.instance.GetBoss().SetBossExpressionWithSound(BossExpression.Rage, BossSound.Ouch0);
				}
			}
			else
			{
				SendBossDamage(iCollision);
			}
			StartCoroutine(BreakHold(holdTime));
		}
		else if (iCollision.gameObject.name == "FastFoodMousePrefab(Clone)" && theJoint == null)
		{
			iCollision.gameObject.GetComponent<WeaponScript>().DestroyWeapon();
			tk2dSprite component3 = GetComponent<tk2dSprite>();
			int spriteIdByName2 = component3.GetSpriteIdByName("BearTrap2");
			component3.spriteId = spriteIdByName2;
			theJoint = base.gameObject.AddComponent<FixedJoint>();
			GHTool.PlaySound(BearTrapSound, base.transform.position, 0.5f);
			DoExplosion(explosionPSOnBossPrefab[Random.Range(0, explosionPSOnBossPrefab.Length - 1)], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.gameObject.transform.position);
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective21).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective21);
			}
			StartCoroutine(BreakHold(3f));
		}
	}

	public void EndHold()
	{
		if (theJoint != null)
		{
			theJoint.connectedBody = null;
			Object.DestroyObject(theJoint);
		}
		tk2dSprite component = GetComponent<tk2dSprite>();
		int spriteIdByName = component.GetSpriteIdByName("BearTrap1");
		component.spriteId = spriteIdByName;
		GetComponent<Collider>().isTrigger = true;
		if (weight != null)
		{
			weight.GetComponent<Collider>().isTrigger = true;
		}
		DoExplosion(explosionPSOnBossPrefab[Random.Range(0, explosionPSOnBossPrefab.Length - 1)], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.gameObject.transform.position);
		AutoDestroyObject component2 = GetComponent<AutoDestroyObject>();
		component2.StartCoroutine(component2.doDestroyObject());
	}

	private IEnumerator BreakHold(float waitTime)
	{
		yield return new WaitForSeconds(waitTime);
		EndHold();
	}
}
