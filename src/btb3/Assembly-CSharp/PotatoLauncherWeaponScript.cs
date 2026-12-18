using System.Collections;
using UnityEngine;

public class PotatoLauncherWeaponScript : GrenadeWeaponScript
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

	protected bool canHitAgain = true;

	protected float hitCoolDown = 0.1f;

	protected int numberOfWallHits;

	public float grapplRevTime = 1f;

	public GameObject[] explosionObjectivePrefab;

	public float objectiveExplosionForce = 2000f;

	public float objectiveExplosionTorque = 300f;

	public float objectiveExplosionRadius = 200f;

	public float objectiveExplosionUpwardMult = 100f;

	public AudioClip chipsBagExplodeSound;

	private bool isObjectiveExplode;

	private float scaleMin = 1f;

	private float scaleMax = 1.6f;

	protected override void Start()
	{
		StartCoroutine(StartCanCollideTimer());
		initialRotation = theTransform.rotation;
		if (creationSounds != null)
		{
			SoundManager.instance.PlaySound(creationSounds, base.transform.position);
		}
	}

	public void SpreadMashedPotatoRemnants(Vector3 ExplosionPosition)
	{
		if (mashedPotatoPrefab != null)
		{
			Vector3 position = ExplosionPosition;
			position.z = -0.541f;
			float num = 1f;
			if (isObjectiveExplode)
			{
				num = 0.1f;
			}
			for (float num2 = -2f; num2 <= 2f; num2 += num)
			{
				GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(mashedPotatoPrefab, isPermanent: false);
				if (gameObject != null)
				{
					if (isObjectiveExplode)
					{
						float num3 = Random.Range(scaleMin, scaleMax);
						gameObject.transform.localScale = new Vector3(num3, num3, 1f);
						float value = Random.value;
						if (value < 0.25f)
						{
							GHTool.SwitchImageTo(gameObject, "chips1");
						}
						else if (value < 0.5f)
						{
							GHTool.SwitchImageTo(gameObject, "chips2");
						}
						else if (value < 0.75f)
						{
							GHTool.SwitchImageTo(gameObject, "chips3");
						}
						else
						{
							GHTool.SwitchImageTo(gameObject, "chips1");
						}
					}
					else if (base.weaponLevelInInt == 1)
					{
						float value2 = Random.value;
						if (value2 < 0.25f)
						{
							GHTool.SwitchImageTo(gameObject, "chips1");
						}
						else if (value2 < 0.5f)
						{
							GHTool.SwitchImageTo(gameObject, "chips2");
						}
						else if (value2 < 0.75f)
						{
							GHTool.SwitchImageTo(gameObject, "Fries");
						}
						else
						{
							GHTool.SwitchImageTo(gameObject, "Fries");
						}
					}
					else
					{
						float value3 = Random.value;
						if (value3 < 0.33f)
						{
							GHTool.SwitchImageTo(gameObject, "MashedPotato1");
						}
						else if (value3 < 0.66f)
						{
							GHTool.SwitchImageTo(gameObject, "MashedPotato2");
						}
						else
						{
							GHTool.SwitchImageTo(gameObject, "MashedPotato3");
						}
					}
				}
				if (isObjectiveExplode)
				{
					mashedPotatoExplosionForce = 80f;
				}
				gameObject.transform.position = position;
				gameObject.GetComponent<Rigidbody>().AddRelativeForce(new Vector3(-150f * num2, 0f, 0f) * Mathf.Abs(mashedPotatoExplosionForce));
			}
		}
		if (isObjectiveExplode)
		{
			isObjectiveExplode = false;
		}
	}

	protected void objectiveSquence()
	{
		GHTool.SwitchImageTo(base.gameObject, "PotatoChipsBag");
		CapsuleCollider component = base.gameObject.transform.GetComponent<CapsuleCollider>();
		component.enabled = false;
		BoxCollider component2 = base.gameObject.transform.GetComponent<BoxCollider>();
		component2.enabled = true;
		for (float num = 1f; num < 1.8f; num += 0.05f)
		{
			StartCoroutine(revUpGrappleEnum(num));
		}
		StartCoroutine(waitToDestroy(1.8f));
	}

	private IEnumerator waitToDestroy(float i)
	{
		yield return new WaitForSeconds(i);
		SpreadMashedPotatoRemnants(theTransform.position);
		numberOfWallHits = 0;
		Object.Destroy(base.gameObject);
		if (explosionPrefab != null)
		{
			DoExplosion(explosionObjectivePrefab[0], objectiveExplosionForce, objectiveExplosionTorque, objectiveExplosionRadius, objectiveExplosionUpwardMult, theTransform.position);
		}
		if (chipsBagExplodeSound != null)
		{
			SoundManager.instance.PlaySound(chipsBagExplodeSound, base.transform.position);
		}
		PlayScene.instance.GetBoss().PlayDazzledAction();
		ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia34, 1);
	}

	private IEnumerator revUpGrappleEnum(float i)
	{
		Vector3 scaleChips = base.gameObject.transform.localScale;
		scaleChips.y = i;
		scaleChips.x = i;
		yield return new WaitForSeconds(i);
		base.gameObject.transform.localScale = scaleChips;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject == PlayScene.instance.GetBoss().head.gameObject && numberOfWallHits >= 2)
		{
			isObjectiveExplode = true;
			objectiveSquence();
			return;
		}
		if (iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			numberOfWallHits++;
		}
		else
		{
			numberOfWallHits = 0;
		}
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && canHitAgain)
		{
			canHitAgain = false;
			StartCoroutine(hitCoolDownTimer());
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
		if (hasAttached && hasStabbedBoss)
		{
			hasStabbedBoss = false;
			if (collideBossSounds != null)
			{
				SoundManager.instance.PlaySound(collideBossSounds, base.transform.position);
			}
			SpreadMashedPotatoRemnants(base.gameObject.transform.position);
			Object.Destroy(base.gameObject.GetComponent<Rigidbody>());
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
			float value = Random.value;
			if (value < 0.33f)
			{
				GHTool.SwitchImageTo(base.gameObject, "MashedPotato1");
			}
			else if (value < 0.66f)
			{
				GHTool.SwitchImageTo(base.gameObject, "MashedPotato2");
			}
			else
			{
				GHTool.SwitchImageTo(base.gameObject, "MashedPotato3");
			}
			Vector3 localPosition2 = localPosition;
			localPosition2.z = -0.54f;
			base.gameObject.transform.localScale = new Vector3(1.1f, 1.1f, 1f);
			base.gameObject.transform.localPosition = localPosition2;
			DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.transform.position);
			PlayScene.instance.InstantiateManagedGO(GetExplosionPrefabOnBoss(), base.transform.position, base.transform.rotation);
		}
		if (destroyAfterExplosion)
		{
			DestroyWeapon();
		}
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
		if (explosionSounds.Length > 0 && explosionSounds != null)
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

	protected IEnumerator StartCanCollideTimer()
	{
		yield return new WaitForSeconds(0.02f);
		canCollideWall = true;
	}

	protected IEnumerator hitCoolDownTimer()
	{
		yield return new WaitForSeconds(hitCoolDown);
		canHitAgain = true;
	}
}
