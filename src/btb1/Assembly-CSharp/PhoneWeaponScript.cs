using UnityEngine;

public class PhoneWeaponScript : MeleeWeaponScript
{
	private float phoneLife = 2000f;

	public AudioClip destroySound;

	public GameObject normalDestroyPrefab;

	private int SUB_TYPE_BLACK_BERRY;

	private int SUB_TYPE_NEXUS1 = 1;

	private int SUB_TYPE_IPHONE = 2;

	public void setSubType(int iSubType)
	{
		tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
		component.spriteId = component.GetSpriteIdByName("phone" + (iSubType + 1));
		subType = iSubType;
	}

	protected override void Start()
	{
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
		Vector3 zero = Vector3.zero;
		if (aimPosition == Vector3.zero)
		{
			float num = -0.3f;
			float num2 = 0.3f;
			float x = (num - num2) * Random.value + num2;
			zero = new Vector3(x, 1f, 0f);
		}
		else
		{
			zero = aimPosition - base.transform.position;
		}
		force *= initialForce;
		base.gameObject.rigidbody.AddForce(zero.normalized * force * base.gameObject.rigidbody.mass);
		Quaternion rotation = Quaternion.LookRotation(zero, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		base.gameObject.transform.rotation = rotation;
		GHUtility.PlaySound(creationSounds, base.transform.position);
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if ((explosionCount >= maximumExplosionTimes && maximumExplosionTimes != -1) || !(explosionCoolDownTimer <= 0f) || (!dragger.isBeingDragged && onlyExplodeOnDragged))
		{
			return;
		}
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (!(sqrMagnitude >= velocityToExplode) || !(collision.gameObject.tag == "BodyPart"))
		{
			return;
		}
		SendBossDamage(collision);
		GHUtility.PlaySound(collideBossSounds, base.transform.position);
		DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
		explosionCoolDownTimer = explosionCoolDown;
		phoneLife -= sqrMagnitude;
		if (phoneLife < 0f)
		{
			if ((double)Random.value < 0.1)
			{
				DoHugeExplosion(2f, 2000f, 2f, base.transform.position);
			}
			else
			{
				Object.Instantiate(normalDestroyPrefab, base.transform.position, Quaternion.identity);
			}
			Object.Destroy(base.gameObject);
		}
	}

	public virtual void DoHugeExplosion(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		new MessageMakeBossTalk(BossText.PhoneExploded, BossSound.None, BossExpression.Surprised);
		Vector3 position = iPosition;
		if (destroyAnimationInFrontOfBoss)
		{
			position.z = -0.7f;
		}
		if (GetCurrentExplosionPrefab() != null)
		{
			Object.Instantiate(prefabDestroyAnimation, position, Quaternion.identity);
		}
		GHUtility.PlaySound(Sound.soundExplosion1);
		Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if ((bool)collider)
			{
				if ((bool)collider.rigidbody)
				{
					collider.rigidbody.AddExplosionForce(iPower, iPosition, iRadius, iUpwardMult);
				}
				if (willDetonateOtherObjects)
				{
					DetonateObject(collider.gameObject);
				}
			}
		}
	}

	private void PerformPhoneExplosionAction()
	{
		if (subType == SUB_TYPE_BLACK_BERRY || subType == SUB_TYPE_IPHONE)
		{
			for (int i = 0; i < 6; i++)
			{
				GameObject gameObject = null;
				if (subType == SUB_TYPE_BLACK_BERRY)
				{
					gameObject = Resources.Load("Prefabs/Weapon Prefabs/PineapplePrefab") as GameObject;
				}
				else if (subType == SUB_TYPE_IPHONE)
				{
					gameObject = Resources.Load("Prefabs/Weapon Prefabs/ApplePrefab") as GameObject;
				}
				if ((bool)gameObject)
				{
					Vector3 position = base.transform.position;
					float num = 0.6f;
					position.x += (Random.value - 0.5f) * num;
					position.y += Random.value * num;
					position.z = -0.54f;
					GameObject gameObject2 = Object.Instantiate(gameObject, position, Quaternion.identity) as GameObject;
					gameObject2.rigidbody.AddExplosionForce(100f * (Random.value * 0.5f + 0.5f), base.transform.position, 2.5f);
					float num2 = 180f;
					Vector3 zero = Vector3.zero;
					zero.z = Random.Range(0f - num2, num2);
					gameObject2.transform.eulerAngles = zero;
					DestroyWeapon();
				}
				else
				{
					Debug.LogError("Can't find rock prefab!");
				}
			}
		}
		else if (subType == SUB_TYPE_NEXUS1)
		{
			GameObject original = Resources.Load("Prefabs/Weapon Prefabs/ShurikenPrefab") as GameObject;
			GameObject gameObject3 = Object.Instantiate(original, base.transform.position, Quaternion.identity) as GameObject;
			ShurikenWeaponScript component = gameObject3.GetComponent<ShurikenWeaponScript>();
			component.InitialLaunch(bossBody.transform.position, 800f);
			component.hitTimes = 10;
			DestroyWeapon();
		}
	}
}
