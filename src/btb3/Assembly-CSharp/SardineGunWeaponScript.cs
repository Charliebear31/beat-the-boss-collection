using System.Collections;
using UnityEngine;

public class SardineGunWeaponScript : GrenadeWeaponScript
{
	public bool willAttachToBoss = true;

	public bool willAttachToWall = true;

	public GameObject mashedPotatoPrefab;

	protected Quaternion initialRotation;

	protected float mashedPotatoExplosionForce = 10f;

	protected bool hasAttached;

	protected bool hasStabbedBoss;

	protected bool canCollideWall;

	protected bool destroyAfterExplosion;

	protected const float MIN_FLY_TIME_TO_STAB_WALL = 0.02f;

	public float flopCoolTime = 2f;

	protected bool floppable = true;

	public ParticleSystem spit;

	public AudioClip FlapSound;

	private float scaleMin = 0.8f;

	private float scaleMax = 1.2f;

	private float chanceToNotStick = 0.8f;

	private int CounterJump;

	protected bool canCollide = true;

	public AudioClip SlapSound;

	protected override void Start()
	{
		if (spit != null)
		{
			spit.enableEmission = true;
		}
		StartCoroutine(StartCanCollideTimer());
		initialRotation = theTransform.rotation;
		float num = Random.Range(scaleMin, scaleMax);
		base.gameObject.transform.localScale = new Vector3(num, num, 1f);
		if (creationSounds != null)
		{
			SoundManager.instance.PlaySound(creationSounds, base.transform.position);
		}
	}

	protected override void Update()
	{
		base.Update();
		if (floppable && base.gameObject.transform.localPosition.y < PlayScene.instance.getStageFloorY() + 0.05f)
		{
			FlopFish();
		}
	}

	private IEnumerator JumpOutOfArena()
	{
		yield return new WaitForSeconds(7.5f);
		DestroyWeapon();
	}

	protected virtual void FlopFish()
	{
		if (CounterJump == 2)
		{
			DestroyWeapon();
		}
		float num = Mathf.Abs(PlayScene.instance.getStageFloorY() - theTransform.position.y);
		if (Random.value < 0.7f)
		{
			CounterJump++;
			if (spit != null)
			{
				spit.enableEmission = true;
			}
			base.gameObject.GetComponent<Rigidbody>().AddForce(Vector3.up * 3f, ForceMode.VelocityChange);
			base.gameObject.GetComponent<Rigidbody>().AddTorque(Vector3.forward * 3f);
			floppable = false;
			StartCoroutine(flopCoolDown());
		}
	}

	protected virtual IEnumerator flopCoolDown()
	{
		int counter = 0;
		if (SlapSound != null)
		{
			SoundManager.instance.PlaySound(SlapSound, base.transform.position);
		}
		for (; counter != 4; counter++)
		{
			yield return new WaitForSeconds(0.1f);
			GHTool.SwitchImageTo(base.gameObject, "Sardine_MouthClosed");
			yield return new WaitForSeconds(0.1f);
			GHTool.SwitchImageTo(base.gameObject, "Sardine");
			yield return new WaitForSeconds(0.1f);
			GHTool.SwitchImageTo(base.gameObject, "Sardine_flap1");
			yield return new WaitForSeconds(0.1f);
			GHTool.SwitchImageTo(base.gameObject, "Sardine_flap2");
		}
		yield return new WaitForSeconds(0.3f);
		floppable = true;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (floppable)
		{
			floppable = false;
			StartCoroutine(flopCoolDown());
		}
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (!hasAttached && willAttachToBoss)
			{
				hasAttached = true;
				hasStabbedBoss = true;
			}
		}
		else if (iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			if (!hasAttached && willAttachToWall && canCollideWall)
			{
				hasAttached = true;
			}
		}
		else if (!hasAttached && willAttachToWall && canCollideWall)
		{
			hasAttached = true;
		}
		if (!hasAttached || !canCollide)
		{
			return;
		}
		canCollide = false;
		if (hasStabbedBoss)
		{
			SoundManager.instance.PlaySound(SlapSound, base.transform.position);
			base.gameObject.GetComponent<Rigidbody>().isKinematic = true;
			Vector3 localPosition = PlayScene.instance.GetBoss().transform.localPosition;
			if (Random.value <= 0.25f)
			{
				localPosition.x += 0.1f;
				localPosition.y -= 0.1f;
			}
			else if (Random.value > 0.25f && Random.value <= 0.5f)
			{
				localPosition.x -= 0.1f;
				localPosition.y += 0.1f;
			}
			else if (Random.value > 0.5f && Random.value <= 0.75f)
			{
				localPosition.x += 0.1f;
				localPosition.y += 0.1f;
			}
			PlayScene.instance.GetBoss().AttachToBoss(base.gameObject, iCollision.gameObject);
			base.gameObject.GetComponent<Collider>().enabled = false;
			GHTool.SwitchImageTo(base.gameObject, "Sardine");
			Vector3 localPosition2 = localPosition;
			localPosition2.z = -0.54f;
			base.gameObject.transform.localPosition = localPosition2;
			float value = Random.value;
			if (value < chanceToNotStick)
			{
				HitAndPassFish();
			}
			else
			{
				BossScript boss = PlayScene.instance.GetBoss();
				if (Random.value < 0.2f)
				{
					boss.SetBossExpressionWithSound(BossExpression.Puke, BossSound.Puke);
				}
				GameObject gameObj = base.gameObject;
				StartCoroutine(CoolDownOnceFishAttached(boss, gameObj));
			}
			DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.transform.position);
			PlayScene.instance.InstantiateManagedGO(GetExplosionPrefabOnBoss(), base.transform.position, base.transform.rotation);
		}
		coolDown();
	}

	protected virtual IEnumerator coolDown()
	{
		yield return new WaitForSeconds(1f);
		canCollide = true;
		floppable = true;
	}

	protected void HitAndPassFish()
	{
		PlayScene.instance.GetBoss().DetachFromBoss(base.gameObject);
		base.gameObject.GetComponent<Rigidbody>().isKinematic = false;
		base.gameObject.GetComponent<Collider>().enabled = true;
	}

	protected virtual IEnumerator CoolDownOnceFishAttached(BossScript bossSc, GameObject gameObj)
	{
		for (int counter = 0; counter != 6; counter++)
		{
			yield return new WaitForSeconds(0.2f);
			GHTool.SwitchImageTo(gameObj, "Sardine_MouthClosed");
			yield return new WaitForSeconds(0.2f);
			GHTool.SwitchImageTo(gameObj, "Sardine");
			yield return new WaitForSeconds(0.1f);
			GHTool.SwitchImageTo(gameObj, "Sardine_flap1");
			yield return new WaitForSeconds(0.1f);
			GHTool.SwitchImageTo(gameObj, "Sardine_flap2");
		}
		bossSc.DetachFromBoss(gameObj);
		gameObj.GetComponent<Rigidbody>().isKinematic = false;
		gameObj.GetComponent<Collider>().enabled = true;
	}

	public override void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		Vector3 position = iPosition;
		position.z = -0.54f;
		if (!(explosionPrefab[base.weaponLevelInInt] != null))
		{
			return;
		}
		Object.Instantiate(explosionPrefab[base.weaponLevelInInt], position, Quaternion.identity);
		if (explosionSounds.Length > 0)
		{
			SoundManager.instance.PlaySound(explosionSounds, base.transform.position);
		}
		if (!(explosionForce > 1f))
		{
			return;
		}
		Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if ((bool)collider)
			{
				BodyPart component = collider.gameObject.GetComponent<BodyPart>();
				if (component != null && component.bodyPartType == BodyPartType.Head)
				{
					SendBossDamage(component);
				}
				if ((bool)collider.GetComponent<Rigidbody>())
				{
					collider.GetComponent<Rigidbody>().AddExplosionForce(iPower, iPosition, iRadius, iUpwardMult);
				}
				if (canDetonateOtherObject)
				{
					DetonateObject(collider.gameObject);
				}
			}
		}
	}

	public override void DestroyWeapon()
	{
		StartCoroutine(SelfDestruct());
	}

	private IEnumerator SelfDestruct()
	{
		if (Random.Range(0, 100) < 50)
		{
			GetComponent<Rigidbody>().AddForce(300f, 300f, 0f);
			GetComponent<Rigidbody>().AddTorque(Vector3.forward * 5f);
		}
		else
		{
			GetComponent<Rigidbody>().AddForce(-300f, 300f, 0f);
			GetComponent<Rigidbody>().AddTorque(Vector3.forward * 5f);
		}
		GetComponent<Collider>().isTrigger = true;
		yield return new WaitForSeconds(1.5f);
		Object.Destroy(base.gameObject);
	}

	protected IEnumerator StartCanCollideTimer()
	{
		yield return new WaitForSeconds(0.02f);
		canCollideWall = true;
	}
}
