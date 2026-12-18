using UnityEngine;

public class ButcherKnifeWeaponScript : MeleeWeaponScript
{
	public GameObject bloodPrefab;

	private int bloodLevel;

	protected int hitCount;

	public string bloodStringName;

	protected override void Start()
	{
	}

	protected override void Update()
	{
		base.Update();
	}

	protected override void FixedUpdate()
	{
	}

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
				MonoBehaviour.print("Hitcount:" + hitCount + "  chance:" + num);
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

	protected virtual void AddBlood()
	{
		Transform transform = base.gameObject.transform.FindChild("Blood");
		MonoBehaviour.print("transform blood: " + transform);
		GameObject gameObject;
		if (transform == null)
		{
			gameObject = Object.Instantiate(bloodPrefab) as GameObject;
			gameObject.name = "Blood";
			gameObject.transform.parent = base.gameObject.transform;
			gameObject.transform.localPosition = Vector3.zero;
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localScale = new Vector3(1f, 1f, 1f);
			bloodLevel = 0;
		}
		else
		{
			gameObject = transform.gameObject;
			bloodLevel++;
		}
		tk2dSprite component = gameObject.GetComponent<tk2dSprite>();
		int num = 0;
		if (bloodLevel >= 3)
		{
			num = component.GetSpriteIdByName(bloodStringName + "3");
		}
		else if (bloodLevel == 2)
		{
			num = component.GetSpriteIdByName(bloodStringName + "2");
		}
		else if (bloodLevel <= 1)
		{
			num = component.GetSpriteIdByName(bloodStringName + "1");
		}
		if (num != 0)
		{
			component.spriteId = num;
		}
		AutoDestroyObject component2 = gameObject.GetComponent<AutoDestroyObject>();
		component2.ResetDestroyTimer();
	}
}
