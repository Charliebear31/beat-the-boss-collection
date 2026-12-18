using System;
using System.Collections;
using UnityEngine;

public class EggWeaponScript : FoodWeaponScript
{
	public GameObject[] creatures;

	public int hatchCount = 10;

	public float forceUp = 1000f;

	protected string[] partNames;

	private int index;

	private int count;

	private bool rightFoot;

	private bool leftFoot;

	private bool body;

	public bool isRotten;

	public float chanceToBarf = 0.25f;

	public float chanceToExplodeRemainsOnScreen = 0.3f;

	protected override void Start()
	{
		base.Start();
		partNames = new string[5];
		StartCoroutine(CompContacts());
		DetonatableObjectScript component = base.gameObject.GetComponent<DetonatableObjectScript>();
		component.detonateCall = (DetonatableObjectScript.DetonateCall)Delegate.Combine(component.detonateCall, new DetonatableObjectScript.DetonateCall(DetonationExplosion));
	}

	protected void OnCollisionStay(Collision iCollision)
	{
		if (iCollision.contacts.Length > 0)
		{
			partNames[index] = iCollision.contacts[0].otherCollider.gameObject.name;
			index = (index + 1) % partNames.Length;
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (!(sqrMagnitude >= velocityToExplode))
		{
			return;
		}
		if (collision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (UnityEngine.Random.value > 0.9f)
			{
				SendBossDamage(collision, iCanSetExpression: false);
				if (!PlayScene.instance.GetBoss().IsBossDead())
				{
					PlayScene.instance.GetBoss().SetBossExpressionWithSound(BossExpression.Surprised, BossSound.Ah);
				}
			}
			else
			{
				SendBossDamage(collision);
			}
			SoundManager.instance.PlaySound(collideBossSounds, base.transform.position);
			if (explosionPSOnBossPrefab[base.weaponLevelInInt] != null)
			{
				Vector3 vector = (base.transform.position + collision.transform.position) / 2f;
				vector.z = -0.7f;
				DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.transform.position);
			}
			float randomScale = 1f;
			float randomPos = 0.1f;
			if (collision.gameObject.name == "head")
			{
				ShowFruitRemains(prefabRemainsOnHead, collision.gameObject.transform.position, collision.gameObject, randomScale, randomPos);
			}
			else
			{
				randomScale = 0.5f;
				randomPos = 0.05f;
				ShowFruitRemains(prefabRemainsOnBody, collision.gameObject.transform.position, collision.gameObject, randomScale, randomPos);
			}
			if (destoryOnHit)
			{
				DestroyWeapon();
			}
			else if (!canExplodeMultipleTimes)
			{
				velocityToExplode = 100000f;
			}
			if (isRotten && GameModel.IsRatedR() && UnityEngine.Random.value < chanceToBarf)
			{
				PlayScene.instance.GetCurrentBoss().PlayPukingAction();
			}
		}
		else
		{
			SoundManager.instance.PlaySound(collideWallSounds, base.transform.position);
			if (explosionPSOnBossPrefab[base.weaponLevelInInt] != null)
			{
				Vector3 vector2 = (base.transform.position + collision.transform.position) / 2f;
				vector2.z = -0.7f;
				DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.transform.position);
			}
			if (prefabRemainsOnOther != null && prefabRemainsOnOther.Length >= 1)
			{
				CreateRemains(collision.gameObject, base.transform.position, prefabRemainsOnOther[UnityEngine.Random.Range(0, prefabRemainsOnOther.Length)]);
			}
		}
		if (destoryOnHit)
		{
			DestroyWeapon();
		}
		else if (!canExplodeMultipleTimes)
		{
			velocityToExplode = 100000f;
		}
	}

	protected IEnumerator CompContacts()
	{
		while (true)
		{
			yield return new WaitForSeconds(0.3f);
			rightFoot = false;
			leftFoot = false;
			body = false;
			for (int i = 0; i < partNames.Length; i++)
			{
				if (partNames[i] == "rightFoot")
				{
					rightFoot = true;
				}
				else if (partNames[i] == "leftFoot")
				{
					leftFoot = true;
				}
				else if (partNames[i] == "body")
				{
					body = true;
				}
				partNames[i] = string.Empty;
			}
			if (!rightFoot || !leftFoot || !body)
			{
				continue;
			}
			count++;
			if (count >= hatchCount)
			{
				SoundManager.instance.PlaySound(collideBossSounds, base.transform.position);
				if (explosionPSOnBossPrefab[base.weaponLevelInInt] != null)
				{
					base.DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.transform.position);
				}
				GameObject iPrefab = creatures[UnityEngine.Random.Range(0, creatures.Length)];
				GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(iPrefab);
				Vector3 position = base.transform.position;
				position.z = -0.48f;
				gameObject.transform.position = position;
				PlayScene.instance.GetBoss().body.GetComponent<Rigidbody>().AddForce(Vector3.up * forceUp, ForceMode.Acceleration);
				base.DestroyWeapon();
			}
		}
	}

	protected void DetonationExplosion()
	{
		Collider[] array = Physics.OverlapSphere(base.transform.position, explosionRadius);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if (!collider)
			{
				continue;
			}
			float randomScale = 1f;
			float randomPos = 0.1f;
			BodyPart component = collider.gameObject.GetComponent<BodyPart>();
			if (component != null)
			{
				if (component.bodyPartType == BodyPartType.Head)
				{
					ShowFruitRemains(prefabRemainsOnHead, component.gameObject.transform.position, component.gameObject, randomScale, randomPos);
					continue;
				}
				randomScale = 0.5f;
				randomPos = 0.05f;
				ShowFruitRemains(prefabRemainsOnBody, component.gameObject.transform.position, component.gameObject, randomScale, randomPos);
			}
		}
		if (UnityEngine.Random.value <= chanceToExplodeRemainsOnScreen)
		{
		}
		UnityEngine.Object.Destroy(base.gameObject);
	}
}
