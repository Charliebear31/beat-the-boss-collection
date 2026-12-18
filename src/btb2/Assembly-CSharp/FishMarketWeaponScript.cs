using System.Collections;
using UnityEngine;

public class FishMarketWeaponScript : MonoBehaviour
{
	public enum WeaponType
	{
		Starfish,
		SeaUrchin,
		Swordfish,
		Clam,
		Crab,
		Fish,
		Shrimp
	}

	public WeaponType weaponType;

	public float timeToThrowBack = 0.3f;

	public GameObject HitPS;

	public AudioClip DizzySound;

	public AudioClip HitSound;

	protected BossScript boss;

	protected Transform bossHeadT;

	protected Transform bossBodyT;

	protected Transform theTransform;

	protected bool collided;

	protected float differenceX;

	protected float differenceY;

	protected float extraScale = 1f;

	protected float randomForce;

	protected float flip = 1f;

	protected virtual void Start()
	{
		boss = PlayScene.instance.GetBoss();
		theTransform = base.transform;
		theTransform.parent = PlayScene.instance.GetCurrentStage().transform;
		bossBodyT = PlayScene.instance.GetBossBodyTransform();
		bossHeadT = PlayScene.instance.GetBossHeadTransform();
		float aspect = PlayScene.instance.mainCamera.aspect;
		if (weaponType == WeaponType.Starfish || weaponType == WeaponType.Clam || weaponType == WeaponType.SeaUrchin || weaponType == WeaponType.Shrimp || weaponType == WeaponType.Crab)
		{
			switch (Random.Range(1, 4))
			{
			case 1:
				theTransform.position = new Vector3(0f - aspect, Random.Range(-1f, 1f), -0.54f);
				break;
			case 2:
				theTransform.position = new Vector3(aspect * Random.Range(-1f, 1f), -1f, -0.54f);
				break;
			case 3:
				theTransform.position = new Vector3(aspect, Random.Range(-1f, 1f), -0.54f);
				break;
			}
			theTransform.localScale += Vector3.one * extraScale;
			differenceX = (bossHeadT.position.x - theTransform.position.x) / timeToThrowBack;
			differenceY = (bossHeadT.position.y - theTransform.position.y) / timeToThrowBack;
			randomForce = (bossHeadT.position.x - theTransform.position.x) * 100f;
		}
		else if (weaponType == WeaponType.Fish)
		{
			flip = 1 - Random.Range(0, 2) * 2;
			theTransform.localScale = new Vector3(0.4f, 0.4f, 1f);
			theTransform.localScale *= flip;
			theTransform.position = new Vector3(flip * aspect, Random.Range(-1f, 1f), -0.54f);
			differenceX = (bossBodyT.position.x - theTransform.position.x) / timeToThrowBack;
			differenceY = (bossBodyT.position.y - theTransform.position.y) / timeToThrowBack;
		}
		else if (weaponType == WeaponType.Swordfish)
		{
			flip = 1 - Random.Range(0, 2) * 2;
			theTransform.position = new Vector3(flip * aspect, Random.Range(-1f, 1f), -0.48f);
			theTransform.localScale = new Vector3(0.7f * flip, 0.7f, 1f);
			differenceX = (bossBodyT.position.x - theTransform.position.x) / timeToThrowBack;
			differenceY = (bossBodyT.position.y - theTransform.position.y) / timeToThrowBack;
			Quaternion rotation = Quaternion.LookRotation(bossBodyT.position - theTransform.position);
			rotation.x = 0f;
			rotation.y = 0f;
			theTransform.rotation = rotation;
		}
		base.gameObject.AddComponent<destroyThisTimed>().destroyTime = 10f;
	}

	protected virtual void Update()
	{
		float deltaTime = Time.deltaTime;
		if (collided || !(boss != null))
		{
			return;
		}
		if (weaponType == WeaponType.Starfish || weaponType == WeaponType.SeaUrchin || weaponType == WeaponType.Clam || weaponType == WeaponType.Crab || weaponType == WeaponType.Shrimp)
		{
			theTransform.Rotate(Vector3.forward * 360f * deltaTime);
			theTransform.position += new Vector3(differenceX * deltaTime, differenceY * deltaTime, 0f);
			if (theTransform.localScale.x > 0.5f)
			{
				theTransform.localScale -= new Vector3(extraScale / timeToThrowBack * deltaTime, extraScale / timeToThrowBack * deltaTime, 0f);
			}
		}
		else if (weaponType == WeaponType.Swordfish || weaponType == WeaponType.Fish)
		{
			theTransform.position += new Vector3(differenceX * deltaTime, differenceY * deltaTime, 0f);
			if (weaponType == WeaponType.Fish)
			{
				theTransform.Rotate(new Vector3(0f, 0f, 360f * deltaTime));
			}
		}
	}

	protected virtual void OnTriggerEnter(Collider _collider)
	{
		if (collided || !(boss != null) || !(_collider.gameObject.tag == GHConst.TAG_BODY_PART))
		{
			return;
		}
		bossBodyT = PlayScene.instance.GetBossBodyTransform();
		bossHeadT = PlayScene.instance.GetBossHeadTransform();
		if (weaponType == WeaponType.Starfish && _collider.gameObject == PlayScene.instance.GetBossHeadTransform().gameObject)
		{
			if (HitPS != null)
			{
				PlayScene.instance.InstantiateManagedGO(HitPS, theTransform.position, Quaternion.identity);
			}
			if (HitSound != null)
			{
				GHTool.PlaySound(HitSound);
			}
			theTransform.position = bossHeadT.position + new Vector3(Random.Range(-0.1f, 0.1f), Random.Range(-0.1f, 0.1f), -0.54f);
			theTransform.parent = bossHeadT;
			collided = true;
		}
		else if (weaponType == WeaponType.SeaUrchin)
		{
			if (HitPS != null)
			{
				PlayScene.instance.InstantiateManagedGO(HitPS, theTransform.position, Quaternion.identity);
			}
			if (HitSound != null)
			{
				GHTool.PlaySound(HitSound);
			}
			theTransform.localScale = Vector3.one;
			theTransform.parent = _collider.gameObject.transform;
			collided = true;
		}
		else if (weaponType == WeaponType.Swordfish)
		{
			if (HitPS != null)
			{
				PlayScene.instance.InstantiateManagedGO(HitPS, theTransform.position, Quaternion.identity);
			}
			if (HitSound != null)
			{
				GHTool.PlaySound(HitSound);
			}
			theTransform.parent = _collider.gameObject.transform;
			collided = true;
		}
		else if (weaponType == WeaponType.Shrimp)
		{
			if (HitPS != null)
			{
				PlayScene.instance.InstantiateManagedGO(HitPS, theTransform.position, Quaternion.identity);
			}
			if (HitSound != null)
			{
				GHTool.PlaySound(HitSound);
			}
			if (boss != null)
			{
				boss.MakeBossFat(40);
				boss.PlayChewingAction(3);
			}
			Object.Destroy(base.gameObject);
		}
		else if (weaponType == WeaponType.Crab || weaponType == WeaponType.Fish)
		{
			theTransform.localScale = new Vector3(0.4f, 0.4f, 1f);
			base.gameObject.AddComponent<Rigidbody>();
			base.gameObject.collider.isTrigger = false;
			base.rigidbody.constraints = (RigidbodyConstraints)56;
			base.rigidbody.mass = 5f;
			base.rigidbody.angularDrag = 1f;
			collided = true;
			if (weaponType == WeaponType.Crab)
			{
				base.rigidbody.AddForce(randomForce, 200f, 0f, ForceMode.Acceleration);
				bossHeadT.gameObject.rigidbody.AddForce(randomForce, 0f, 0f, ForceMode.Acceleration);
			}
			else if (weaponType == WeaponType.Fish)
			{
				base.rigidbody.AddForce(200f * (0f - flip), 200f, 0f, ForceMode.Acceleration);
				bossHeadT.gameObject.rigidbody.AddForce(200f * (0f - flip), 0f, 0f, ForceMode.Acceleration);
				StartCoroutine(fishFlop());
				if (HitPS != null)
				{
					PlayScene.instance.InstantiateManagedGO(HitPS, theTransform.position, Quaternion.identity);
				}
				if (HitSound != null)
				{
					GHTool.PlaySound(HitSound);
				}
			}
			if (weaponType == WeaponType.Crab)
			{
				StartCoroutine(AttackCrab());
			}
		}
		else if (weaponType == WeaponType.Clam)
		{
			theTransform.localScale = Vector3.one;
			base.gameObject.AddComponent<Rigidbody>();
			base.rigidbody.constraints = (RigidbodyConstraints)56;
			base.rigidbody.mass = 5f;
			base.rigidbody.AddForce(randomForce, 200f, 0f, ForceMode.Acceleration);
			bossHeadT.gameObject.rigidbody.AddForce(randomForce, 0f, 0f, ForceMode.Acceleration);
			collided = true;
			GameObject gameObject = null;
			if (HitPS != null)
			{
				gameObject = Object.Instantiate(HitPS, bossHeadT.position + new Vector3(0f, 0.3f, 0f), Quaternion.identity) as GameObject;
			}
			if (gameObject != null)
			{
				gameObject.transform.parent = bossHeadT;
			}
			if (HitSound != null)
			{
				GHTool.PlaySound(HitSound, theTransform.position);
			}
			if (DizzySound != null)
			{
				GHTool.PlaySound(DizzySound, theTransform.position);
			}
			if (boss != null)
			{
				boss.PlayDizzyAction();
			}
		}
		PlayScene.instance.GetBoss().AttackBoss(20f, 10f, WoundID.None, WeaponID.None, null);
	}

	protected virtual void OnCollisionEnter(Collision iCollision)
	{
		if (boss != null && iCollision.gameObject.tag == GHConst.TAG_BODY_PART && weaponType == WeaponType.Crab)
		{
			PlayScene.instance.GetBoss().AttackBoss(5f, 1f, WoundID.Cut, WeaponID.None, iCollision.gameObject.GetComponent<BodyPart>());
			if (HitPS != null)
			{
				PlayScene.instance.InstantiateManagedGO(HitPS, theTransform.position, Quaternion.identity);
			}
			if (HitSound != null)
			{
				GHTool.PlaySound(HitSound);
			}
		}
	}

	protected IEnumerator fishFlop()
	{
		while (base.gameObject.active)
		{
			yield return new WaitForSeconds(2f);
			base.gameObject.rigidbody.AddForce(0f, 100f, 0f, ForceMode.Acceleration);
			if (Random.Range(0, 2) == 0)
			{
				base.rigidbody.AddTorque(new Vector3(0f, 0f, 10f));
			}
			else
			{
				base.rigidbody.AddTorque(new Vector3(0f, 0f, -10f));
			}
			if (HitSound != null)
			{
				GHTool.PlaySound(HitSound);
			}
			yield return null;
		}
	}

	protected IEnumerator AttackCrab()
	{
		double updateTime = 0.02;
		double timestamp = 0.0;
		bool directionflag = false;
		float jumpTime = 1f;
		double Jumptimestamp = 0.0;
		int jumpFource = 500;
		int jumpForwardForce = 500;
		int jumpCount = -1;
		bool keepLooking = true;
		while (base.gameObject.active)
		{
			bossBodyT = PlayScene.instance.GetBossBodyTransform();
			bossHeadT = PlayScene.instance.GetBossHeadTransform();
			if (jumpCount > 0 || jumpCount == -1)
			{
				if ((double)Time.fixedTime - Jumptimestamp > (double)jumpTime)
				{
					Jumptimestamp = Time.time;
					if (directionflag)
					{
						base.gameObject.GetComponent<Rigidbody>().AddForce(jumpForwardForce, 0f, 0f);
						base.gameObject.GetComponent<Rigidbody>().AddForce(0f, jumpFource, 0f);
					}
					else
					{
						base.gameObject.GetComponent<Rigidbody>().AddForce(-jumpForwardForce, 0f, 0f);
						base.gameObject.GetComponent<Rigidbody>().AddForce(0f, jumpFource, 0f);
					}
				}
				if (jumpCount > 0)
				{
					jumpCount--;
				}
			}
			if (keepLooking && (double)Time.fixedTime - timestamp > updateTime)
			{
				timestamp = Time.time;
				Vector3 bossPosition = bossHeadT.position - theTransform.position;
				if (bossHeadT.position.x > theTransform.position.x && !directionflag)
				{
					Vector3 scale = theTransform.localScale;
					scale.x *= -1f;
					theTransform.localScale = scale;
					directionflag = true;
				}
				else if (bossHeadT.position.x < theTransform.position.x && directionflag)
				{
					Vector3 scale2 = theTransform.localScale;
					scale2.x *= -1f;
					theTransform.localScale = scale2;
					directionflag = false;
				}
				Quaternion rotation = Quaternion.LookRotation(bossPosition, new Vector3(0f, 0f, -1f));
				rotation.x = 0f;
				rotation.y = 0f;
				theTransform.rotation = rotation;
			}
			yield return null;
		}
	}
}
