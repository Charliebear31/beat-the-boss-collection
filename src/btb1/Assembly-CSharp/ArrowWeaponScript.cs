using System.Collections;
using UnityEngine;

public class ArrowWeaponScript : WeaponScript
{
	public float[] COOL_DOWN_RAPID_CLICK = new float[3] { 0.4f, 0.3f, 0.2f };

	public float[] COOL_DOWN_AUTO_FIRE = new float[3] { 0.45f, 0.4f, 0.35f };

	public float AUTO_FIRE_WAIT = 0.2f;

	public bool DESTROY_AFTER_EXPLOSION = true;

	public float canCollideTime;

	public GameObject PrefabPSWall;

	public bool autoAim = true;

	public bool willAttachToBoss = true;

	public bool willAttachToWall = true;

	protected float MIN_FLY_TIME_TO_STAB_WALL = 0.02f;

	protected FixedJoint stabJoint;

	public bool destroyColliderAfterStabbed = true;

	public bool needToAttackBossToCreateRemain = true;

	public bool homingEnabled;

	public float homingForce = 100f;

	public float homingMaximumSpeed = 2f;

	public float homingRotateSpeed = 500f;

	protected float weaponTimer;

	protected bool hasAttached;

	protected bool hasStabbedBoss;

	protected bool firstWallGrabbed;

	protected GameObject firstWallGO;

	protected override void Reset()
	{
		base.Reset();
		lastForever = false;
	}

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		StartCoroutine(DisableFirstWallGrabbingSoon());
	}

	private IEnumerator DisableFirstWallGrabbingSoon()
	{
		yield return new WaitForSeconds(0.01f);
		firstWallGrabbed = true;
	}

	private IEnumerator EnableCollider()
	{
		yield return new WaitForSeconds(canCollideTime);
	}

	protected override void Update()
	{
		base.Update();
		weaponTimer += Time.deltaTime;
		if (homingEnabled)
		{
			float num = homingForce * Time.deltaTime * base.gameObject.rigidbody.mass;
			base.gameObject.rigidbody.AddForce((bossBody.transform.position - base.gameObject.transform.position).normalized * num, ForceMode.Force);
			if (base.gameObject.rigidbody.velocity != Vector3.zero)
			{
				Quaternion to = Quaternion.LookRotation(base.gameObject.rigidbody.velocity, new Vector3(0f, 0f, -1f));
				to.x = 0f;
				to.y = 0f;
				base.gameObject.transform.rotation = Quaternion.Slerp(base.gameObject.transform.rotation, to, Time.deltaTime * homingRotateSpeed);
			}
			if (base.gameObject.rigidbody.velocity.sqrMagnitude > homingMaximumSpeed)
			{
				base.gameObject.rigidbody.velocity = base.gameObject.rigidbody.velocity.normalized * homingMaximumSpeed;
			}
		}
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
		Vector3 zero = Vector3.zero;
		GameObject gameObject = base.gameObject;
		if (autoAim || aimPosition == Vector3.zero)
		{
			base.gameObject.layer = 11;
			Vector3 vector = (bossHead.transform.position - bossBody.transform.position) * Random.value + bossBody.transform.position;
			zero = vector - gameObject.transform.position;
		}
		else
		{
			zero = aimPosition - gameObject.transform.position;
		}
		gameObject.rigidbody.AddForce(zero.normalized * initialForce * gameObject.rigidbody.mass);
		Quaternion rotation = Quaternion.LookRotation(zero, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		gameObject.transform.rotation = rotation;
		GHUtility.PlaySound(creationSounds, base.transform.position);
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.tag == "Launcher")
		{
			return;
		}
		bool flag = false;
		if (firstWallGO != null)
		{
		}
		if (!hasAttached)
		{
			bool flag2 = false;
			Vector3 position = base.transform.position;
			if (iCollision.gameObject.tag == "BodyPart")
			{
				position = (base.transform.position + iCollision.transform.position) / 2f;
				hasStabbedBoss = true;
				SendBossDamage(iCollision);
				if (willAttachToBoss)
				{
					flag2 = true;
					base.transform.parent = iCollision.transform;
				}
				GHUtility.PlaySound(collideBossSounds, base.transform.position);
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position, iCollision.gameObject);
			}
			else if (iCollision.gameObject.tag == "Wall")
			{
				if (!firstWallGrabbed)
				{
					firstWallGO = iCollision.gameObject;
					firstWallGrabbed = true;
					flag = true;
				}
				if (firstWallGrabbed && firstWallGO == iCollision.gameObject)
				{
					flag = true;
				}
				if (!flag)
				{
					if (willAttachToWall)
					{
						flag2 = true;
						base.transform.parent = iCollision.transform;
						prefabExplosion = PrefabPSWall;
					}
					GHUtility.PlaySound(collideWallSounds, base.transform.position);
					DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position);
				}
			}
			else
			{
				if (willAttachToWall)
				{
					flag2 = true;
					base.transform.parent = iCollision.transform;
					prefabExplosion = PrefabPSWall;
				}
				GHUtility.PlaySound(collideWallSounds, base.transform.position);
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position);
				MonoBehaviour.print("explode at other object:" + iCollision.gameObject.name);
			}
			if (!flag && flag2)
			{
				Object.Destroy(base.rigidbody);
			}
		}
		if (!flag)
		{
			hasAttached = true;
			if (destroyColliderAfterStabbed)
			{
				StartCoroutine(MakeWeaponLight());
			}
			if (willDetonateOtherObjects)
			{
				DetonateObject(iCollision.gameObject);
			}
			if (DESTROY_AFTER_EXPLOSION)
			{
				DestroyWeapon();
			}
		}
	}

	protected override void AddWallRemains(Vector3 iPosition)
	{
		if (needToAttackBossToCreateRemain && hasStabbedBoss)
		{
			base.AddWallRemains(iPosition);
		}
	}

	protected IEnumerator MakeWeaponLight()
	{
		yield return new WaitForSeconds(0.1f);
		Object.Destroy(base.gameObject.collider);
	}
}
