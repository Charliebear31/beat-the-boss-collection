using System.Collections;
using UnityEngine;

public class SlashWeaponScript : WeaponScript
{
	public float hitVelocitySquare;

	public bool showBrightLight;

	public float explosionCoolDown = 0.3f;

	public bool canOnlySlashBoss = true;

	public Vector2 dragOffset = new Vector2(0f, 0f);

	public GameObject slashingEffect;

	protected GameObject slashingEffectGO;

	protected ParticleSystem slashingPS;

	protected float explosionCoolDownTimer;

	protected bool isSlashing;

	protected Vector3 lastDeltaPosition = Vector3.zero;

	public float minimumSlashingVelocitySquare = 0.15f;

	protected float currentVelocitySquare;

	protected float VELOCITY_DELTA = 0.05f;

	protected BossScript BS;

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		BS = PlayScene.instance.GetBoss();
		if (slashingEffect != null)
		{
			slashingEffectGO = Object.Instantiate(slashingEffect);
			if (slashingEffectGO != null)
			{
				slashingEffectGO.transform.position = base.gameObject.transform.position + ((!(base.gameObject.GetComponent<SphereCollider>() == null)) ? base.gameObject.GetComponent<SphereCollider>().center : Vector3.zero);
				slashingEffectGO.transform.parent = base.gameObject.transform;
				slashingPS = slashingEffectGO.GetComponent<ParticleSystem>();
			}
		}
		StartCoroutine(CheckSlashingVelocity());
	}

	protected override void Update()
	{
		if (explosionCoolDownTimer >= 0f)
		{
			explosionCoolDownTimer -= Time.deltaTime;
		}
	}

	protected virtual void OnTriggerEnter(Collider icollider)
	{
		if (isSlashing && explosionCoolDownTimer <= 0f)
		{
			GameObject gameObject = icollider.gameObject;
			explosionCoolDownTimer = explosionCoolDown;
			if (gameObject.tag == "BodyPart" || !canOnlySlashBoss)
			{
				Vector3 velocity = icollider.GetComponent<Rigidbody>().velocity;
				if (velocity.y <= explosionForce)
				{
					velocity.y = explosionForce;
				}
				else
				{
					velocity.y += explosionForce;
				}
				if (!gameObject.GetComponent<Rigidbody>().isKinematic)
				{
					gameObject.GetComponent<Rigidbody>().velocity = velocity;
				}
				if (explosionPSOnBossPrefab[base.weaponLevelInInt] != null)
				{
					DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, icollider.transform.position);
				}
				if (gameObject.tag == "BodyPart")
				{
					SoundManager.instance.PlaySound(collideBossSounds, base.transform.position);
					SendBossDamage(gameObject.GetComponent<BodyPart>());
					if (gameObject.name == "body")
					{
						if (!gameObject.GetComponent<Rigidbody>().isKinematic)
						{
							gameObject.GetComponent<Rigidbody>().velocity = velocity * 2f;
						}
					}
					else
					{
						GameObject gameObject2 = PlayScene.instance.GetBoss().body.gameObject;
						if (!gameObject2.GetComponent<Rigidbody>().isKinematic)
						{
							gameObject2.GetComponent<Rigidbody>().velocity = velocity;
						}
					}
				}
			}
		}
		icollider.enabled = false;
		icollider.enabled = true;
	}

	public virtual void DoSlash(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos)
	{
		if (isSlashing)
		{
			if (slashingPS != null)
			{
				slashingPS.enableEmission = true;
			}
		}
		else if (slashingPS != null)
		{
			slashingPS.enableEmission = false;
		}
		Vector3 b = iEndedPos;
		b.x += dragOffset.x;
		b.y += dragOffset.y;
		b.z = ((!weaponInFrontOfBoss) ? (-0.48f) : (-0.54f));
		base.gameObject.transform.position = Vector3.Lerp(base.gameObject.transform.position, b, 0.5f);
	}

	public virtual void DoneSlash()
	{
	}

	protected IEnumerator CheckSlashingVelocity()
	{
		while (true)
		{
			currentVelocitySquare = (base.gameObject.transform.position - lastDeltaPosition).sqrMagnitude;
			if (currentVelocitySquare >= minimumSlashingVelocitySquare)
			{
				isSlashing = true;
			}
			else
			{
				isSlashing = false;
			}
			lastDeltaPosition = base.transform.position;
			yield return new WaitForSeconds(VELOCITY_DELTA);
		}
	}
}
