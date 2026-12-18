using System.Collections;
using UnityEngine;

public class MacheteWeaponScript : MeleeWeaponScript
{
	private bool canStab = true;

	private BossScript BS;

	private int hitCount;

	public GameObject bloodPrefab;

	public string bloodStringName = "MacheteBlood";

	private int bloodLevel;

	protected override void Start()
	{
		base.Start();
		BS = PlayScene.instance.GetBoss();
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (hasCollidedBoss)
		{
			return;
		}
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (!(sqrMagnitude >= hitBossVelocitySquare))
		{
			return;
		}
		if (collision.gameObject.tag == "BodyPart")
		{
			hasCollidedBoss = true;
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
				GHTool.PlaySound(collideBossSounds, base.transform.position);
				DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, collision.transform.position);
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
					if (Random.value < 0.95f)
					{
						FixedJoint fixedJoint = base.gameObject.AddComponent<FixedJoint>();
						fixedJoint.breakForce = 100f;
						fixedJoint.connectedBody = collision.rigidbody;
						canStab = false;
						StartCoroutine(RemoveJointSoon(fixedJoint));
						StartCoroutine(CanStabAgainSoon());
					}
					else if (GameModel.IsRatedR() && collision.gameObject.name != "head" && dragScript.isBeingDragged)
					{
						PlayScene.instance.GetBoss().SeverBossLimb(collision.gameObject);
					}
				}
			}
		}
		StartCoroutine(RunHitCoolDownTimer());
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
			gameObject.transform.localPosition = Vector3.back * 0.01f;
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
