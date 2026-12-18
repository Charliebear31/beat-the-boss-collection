using UnityEngine;

public class HandAxeWeaponScript : CrowbarMeleeWeaponScript
{
	public GameObject bloodPrefab;

	private int bloodLevel;

	private int screenBloodLevel;

	protected int hitCount;

	public string bloodStringName;

	public float maxMoveToCharge = 0.5f;

	protected Vector3 lastPos = GHConst.POS_OFF_SCREEN;

	protected override void OnCollisionEnter(Collision collision)
	{
		if (hasCollidedBoss)
		{
			return;
		}
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (!(sqrMagnitude >= hitBossVelocitySquare) || !(collision.gameObject.tag == "BodyPart"))
		{
			return;
		}
		hasCollidedBoss = true;
		StopCoroutine("RunHitCoolDownTimer");
		StartCoroutine("RunHitCoolDownTimer");
		if (GameModel.IsRatedR() && !PlayScene.instance.GetBoss().IsBossDead())
		{
			PlayScene.instance.mainCameraScript.AddScreenBlood();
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
		}
	}

	protected virtual void AddBlood()
	{
		Transform transform = base.gameObject.transform.FindChild("Blood");
		GameObject gameObject;
		if (transform == null)
		{
			gameObject = Object.Instantiate(bloodPrefab) as GameObject;
			gameObject.name = "Blood";
			gameObject.transform.parent = base.gameObject.transform;
			Vector3 zero = Vector3.zero;
			zero.z = -0.1f;
			gameObject.transform.localPosition = zero;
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

	protected override void OnDragBegin()
	{
		base.OnDragBegin();
	}

	protected override void OnDragMoved()
	{
		float f = (velocity = (lastX - base.transform.position.x) / Time.deltaTime);
		if (velocity > MAX_ANGLE)
		{
			velocity = MAX_ANGLE;
		}
		else if (velocity < 0f - MAX_ANGLE)
		{
			velocity = 0f - MAX_ANGLE;
		}
		if (Mathf.Abs(f) > MIN_VELOCITY_TO_FLIP)
		{
			lastX = base.transform.position.x;
			base.transform.Rotate(new Vector3(0f, 0f, 1f), velocity);
		}
		lastPos = base.transform.position;
	}

	protected override void OnDragEnd()
	{
		base.OnDragEnd();
	}
}
