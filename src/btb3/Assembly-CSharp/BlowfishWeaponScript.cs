using System.Collections;
using UnityEngine;

public class BlowfishWeaponScript : MeleeWeaponScript
{
	protected bool attached;

	public float breakForce = float.PositiveInfinity;

	public AudioClip hitSound;

	protected float positionZOffset = -0.54f;

	protected static int fishCount;

	public float minInflateTime = 1f;

	public float maxInflateTime = 5f;

	public float puffingTime = 0.5f;

	public float endInflateTime = 10f;

	public float inflatedUpForceMin = 100f;

	public float inflatedUpForceMax = 200f;

	public float inflatedAttachForce = 10f;

	public float flopCoolTime = 2f;

	protected bool floppable = true;

	protected bool inflated;

	protected bool endInflated;

	protected float inflatedUpForce = 15f;

	protected float screenHeight;

	protected float screenWidth;

	public AudioClip[] InflateSound;

	public AudioClip[] DeflateSound;

	public AudioClip[] killFishSound;

	public GameObject eye;

	protected float eyeRadius;

	protected Vector3 eyeInitPosition = Vector3.zero;

	protected Vector3 eyePosition = Vector3.zero;

	public float eyemovement = 0.05f;

	public GameObject[] explosionPrefab = new GameObject[2];

	public string inflatedSprite = "BlowfishInflated";

	public string deflatedSprite = "BlowfishDeflated";

	private tk2dSprite mySprite;

	public float deflateHeight = 0.54f;

	public float deflateRadius = 0.1f;

	public float inflateHeight = 0.66f;

	public float inflateRadius = 0.24f;

	private CapsuleCollider fishCollider;

	public GameObject customizableObject;

	public bool fishCustomizable = true;

	protected tk2dSprite customSprite;

	private BossScript BS;

	public float shotFishExplodeTime = 1.8f;

	public float fishDeflateScale = 0.5f;

	public float shotFishForce;

	public float homingRotateSpeed;

	public float homingMaximumSpeed;

	public float MaxHomingDistance = 0.1f;

	public Vector3 homingPosition;

	public AudioClip fishShotSound;

	protected bool fishShot;

	protected bool homingRight;

	protected override void Start()
	{
		base.Start();
		BS = PlayScene.instance.GetBoss();
		mySprite = GetComponent<tk2dSprite>();
		fishCollider = base.gameObject.GetComponent<CapsuleCollider>();
		StartCoroutine(inflateFishEnd(endInflateTime));
		SphereCollider component = eye.GetComponent<SphereCollider>();
		eyeRadius = component.radius;
		eyeInitPosition = eye.transform.localPosition;
		eyePosition = eyeInitPosition;
		if (fishCustomizable && customizableObject != null)
		{
			customSprite = customizableObject.GetComponent<tk2dSprite>();
		}
		screenHeight = PlayScene.instance.mainCamera.orthographicSize;
		screenWidth = screenHeight * PlayScene.instance.mainCamera.aspect;
		fishCount = (fishCount + 1) % 10;
		Vector3 position = theTransform.position;
		positionZOffset = position.z - 0.0001f * (float)fishCount;
		position.z = positionZOffset;
		base.gameObject.transform.position = position;
	}

	protected override void Update()
	{
		base.Update();
		if (inflated)
		{
			base.gameObject.GetComponent<Rigidbody>().AddForce(Vector3.up * inflatedUpForce * Time.deltaTime, ForceMode.Acceleration);
			MoveEye();
		}
		else if (fishShot)
		{
			MoveShotFish();
		}
		if (attached)
		{
			Vector3 position = theTransform.position;
			position.z = positionZOffset;
			base.gameObject.transform.position = position;
		}
		else if (floppable)
		{
			FlopFish();
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (floppable)
		{
			floppable = false;
			StartCoroutine(flopCoolDown());
		}
		if (endInflated)
		{
			if (iCollision.gameObject.GetComponent<GunWeaponScript>() != null)
			{
				ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia6, 1);
				GHTool.ScaleTo(base.gameObject, new Vector3(fishDeflateScale, fishDeflateScale, 1f), shotFishExplodeTime);
				inflated = false;
				endInflated = false;
				fishShot = true;
				if ((double)Random.value >= 0.5)
				{
					homingRight = true;
				}
				resetHomingPosition();
				SoundManager.instance.PlaySound(fishShotSound, base.transform.position);
				StartCoroutine(DoExplosion(shotFishExplodeTime));
			}
			else if (iCollision.gameObject.tag == GHConst.TAG_WALL && (double)Mathf.Abs(screenHeight - theTransform.position.y) < (double)inflateRadius * 1.5)
			{
				DoExplosion(iCollision.transform.position);
			}
		}
		else
		{
			if (inflated || fishShot)
			{
				return;
			}
			base.OnCollisionEnter(iCollision);
			bool flag = false;
			ContactPoint[] contacts = iCollision.contacts;
			foreach (ContactPoint contactPoint in contacts)
			{
				if (contactPoint.thisCollider.name == "spike")
				{
					flag = true;
				}
			}
			float sqrMagnitude = GetComponent<Rigidbody>().velocity.sqrMagnitude;
			if (!flag || attached || !(iCollision.gameObject.tag == GHConst.TAG_BODY_PART) || !(sqrMagnitude > 0.1f))
			{
				return;
			}
			BossScript boss = PlayScene.instance.GetBoss();
			if (!(boss != null) || (!(iCollision.gameObject == boss.head.gameObject) && !(iCollision.gameObject == boss.body.gameObject)))
			{
				return;
			}
			if (GetExplosionPrefabOnBoss() != null)
			{
				PlayScene.instance.InstantiateManagedGO(GetExplosionPrefabOnBoss(), base.transform.position, base.transform.rotation);
			}
			if (hitSound != null)
			{
				SoundManager.instance.PlaySound(hitSound, base.transform.position);
			}
			if (!attached && sqrMagnitude > 1f)
			{
				attached = true;
				SpringJoint springJoint = base.gameObject.AddComponent<SpringJoint>();
				if (springJoint != null)
				{
					springJoint.transform.position = iCollision.gameObject.transform.position;
					springJoint.connectedBody = iCollision.gameObject.GetComponent<Rigidbody>();
					springJoint.breakForce = breakForce;
					springJoint.maxDistance = springJoint.minDistance;
					springJoint.spring = 1000f;
				}
				float num = minInflateTime + (maxInflateTime - minInflateTime) * Random.value;
				float num2 = puffingTime;
				if (Random.value < 0.2f)
				{
					num = 0f;
					num2 = 0.5f;
				}
				StartCoroutine(inflateFish(num));
				StartCoroutine(DoExplosion(num + num2));
			}
		}
	}

	protected virtual IEnumerator inflateFishEnd(float inflateTime)
	{
		yield return new WaitForSeconds(inflateTime);
		if (!attached)
		{
			inflateFish();
			endInflated = true;
		}
	}

	protected virtual IEnumerator inflateFish(float inflateTime)
	{
		yield return new WaitForSeconds(inflateTime);
		inflateFish();
	}

	protected virtual IEnumerator deflateFish(float deflateTime)
	{
		yield return new WaitForSeconds(deflateTime);
		deflateFish();
	}

	protected virtual void inflateFish()
	{
		SoundManager.instance.PlaySound(InflateSound, base.transform.position);
		int spriteIdByName = mySprite.GetSpriteIdByName(inflatedSprite);
		mySprite.spriteId = spriteIdByName;
		if (fishCustomizable && customSprite != null)
		{
			spriteIdByName = customSprite.GetSpriteIdByName(inflatedSprite + "_gradient");
			customSprite.spriteId = spriteIdByName;
			SkinChangeHandler(weaponID, currentSkin);
			customizableObject.transform.localScale = new Vector3(2f, 2f, 1f);
		}
		fishCollider.radius = inflateRadius;
		fishCollider.height = inflateHeight;
		inflated = true;
		if (attached && BS != null)
		{
			Vector3 normalized = (base.transform.position - BS.transform.position).normalized;
			base.gameObject.GetComponent<Rigidbody>().AddForce(inflatedAttachForce * normalized, ForceMode.Impulse);
		}
		eye.SetActive(value: true);
		inflatedUpForce = Random.Range(inflatedUpForceMin, inflatedUpForceMax);
	}

	protected virtual void deflateFish()
	{
		SoundManager.instance.PlaySound(DeflateSound, base.transform.position);
		int spriteIdByName = mySprite.GetSpriteIdByName(deflatedSprite);
		mySprite.spriteId = spriteIdByName;
		if (fishCustomizable && customSprite != null)
		{
			spriteIdByName = customSprite.GetSpriteIdByName(deflatedSprite + "_gradient");
			customSprite.spriteId = spriteIdByName;
			SkinChangeHandler(weaponID, currentSkin);
			customizableObject.transform.localScale = new Vector3(1f, 1f, 1f);
		}
		fishCollider.radius = deflateRadius;
		fishCollider.height = deflateHeight;
		inflated = false;
		eye.SetActive(value: false);
	}

	public IEnumerator DoExplosion(float explosionDelay)
	{
		yield return new WaitForSeconds(explosionDelay);
		DoExplosion(theTransform.position);
	}

	public override void DoExplosion(Vector3 iPosition)
	{
		DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
	}

	public virtual void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		Vector3 position = iPosition;
		if (explosionPSInFrontOfBoss)
		{
			position.z = -0.54f;
		}
		if (explosionPrefab[base.weaponLevelInInt] != null)
		{
			Object.Instantiate(explosionPrefab[base.weaponLevelInInt], position, Quaternion.identity);
			if (explosionSounds.Length > 0)
			{
				SoundManager.instance.PlaySound(killFishSound, base.transform.position);
			}
			if (explosionForce > 1f)
			{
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
		}
		DestroyWeapon();
	}

	protected virtual void FlopFish()
	{
		float num = Mathf.Abs(PlayScene.instance.getStageFloorY() - theTransform.position.y);
		if (num <= deflateRadius && Random.value < 0.1f)
		{
			GameObject gameObject = null;
			gameObject = explosionPSOnWallPrefab[base.weaponLevelInInt];
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			floppable = false;
			StartCoroutine(flopCoolDown());
		}
	}

	protected virtual IEnumerator flopCoolDown()
	{
		yield return new WaitForSeconds(flopCoolTime);
		floppable = true;
	}

	protected virtual void MoveEye()
	{
		if (inflated && eye != null)
		{
			Vector3 vector = new Vector3(Random.value, Random.value, 0f);
			if ((double)Random.value >= 0.5)
			{
				vector.x *= -1f;
			}
			if ((double)Random.value >= 0.5)
			{
				vector.y *= -1f;
			}
			vector = vector.normalized * eyemovement;
			eyePosition += vector;
			if (eyePosition.x > eyeInitPosition.x + eyeRadius)
			{
				eyePosition.x = eyeInitPosition.x + eyeRadius;
			}
			if (eyePosition.x < eyeInitPosition.x - eyeRadius)
			{
				eyePosition.x = eyeInitPosition.x - eyeRadius;
			}
			if (eyePosition.y > eyeInitPosition.y + eyeRadius)
			{
				eyePosition.y = eyeInitPosition.y + eyeRadius;
			}
			if (eyePosition.y < eyeInitPosition.y - eyeRadius)
			{
				eyePosition.y = eyeInitPosition.y - eyeRadius;
			}
			eye.transform.localPosition = eyePosition;
		}
	}

	protected virtual void MoveShotFish()
	{
		if ((theTransform.position - homingPosition).sqrMagnitude < MaxHomingDistance)
		{
			resetHomingPosition();
		}
		if (base.gameObject.GetComponent<Rigidbody>() != null && BS != null)
		{
			float num = shotFishForce * Time.deltaTime;
			base.gameObject.GetComponent<Rigidbody>().AddForce((homingPosition - base.gameObject.transform.position).normalized * num, ForceMode.Acceleration);
			if (base.gameObject.GetComponent<Rigidbody>().velocity != Vector3.zero)
			{
				Quaternion b = Quaternion.LookRotation(base.gameObject.GetComponent<Rigidbody>().velocity, new Vector3(0f, 0f, -1f));
				b.x = 0f;
				b.y = 0f;
				base.gameObject.transform.rotation = Quaternion.Slerp(base.gameObject.transform.rotation, b, Time.deltaTime * homingRotateSpeed);
			}
			if (base.gameObject.GetComponent<Rigidbody>().velocity.magnitude > homingMaximumSpeed)
			{
				base.gameObject.GetComponent<Rigidbody>().velocity = base.gameObject.GetComponent<Rigidbody>().velocity.normalized * homingMaximumSpeed;
			}
		}
	}

	protected virtual void resetHomingPosition()
	{
		float y = screenHeight * Random.value;
		float num = screenWidth - 0.5f;
		if (homingRight)
		{
			homingPosition = new Vector3(num, y, theTransform.position.z);
			homingRight = false;
		}
		else
		{
			homingPosition = new Vector3(0f - num, y, theTransform.position.z);
			homingRight = true;
		}
	}
}
