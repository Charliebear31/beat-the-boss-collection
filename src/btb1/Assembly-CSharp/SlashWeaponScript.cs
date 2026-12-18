using UnityEngine;

public class SlashWeaponScript : WeaponScript
{
	public int maximumExplosionTimes = -1;

	public float velocityToExplode;

	public float explosionCoolDown = 0.3f;

	public bool showBrightLight;

	public float launchSpeed = 10f;

	public bool canOnlySlashBoss = true;

	public Vector2 dragOffset = new Vector2(0f, 0f);

	protected Vector3 startSlashPosition;

	protected Vector3 lastDeltaPosition;

	protected ForegroundController foregroundController;

	protected float explosionCoolDownTimer;

	protected int explosionCount;

	protected bool isSlashing;

	protected ParticleEmitter fireworkPS;

	protected ParticleSystem slashingPS;

	protected float MIN_SLASH_VELOCITY = 0.15f;

	protected float MIN_SLASH_DISTANCE = 3f;

	protected float currentVelocity;

	protected float velocityTimer;

	protected float VELOCITY_DELTA = 0.05f;

	protected override void Reset()
	{
		base.Reset();
		lastForever = true;
	}

	protected override void Awake()
	{
		base.Awake();
		slashingPS = base.gameObject.GetComponent<ParticleSystem>();
	}

	protected override void Start()
	{
		base.Start();
		foregroundController = GameObject.Find("Controllers/PlaySceneController").GetComponent<ForegroundController>();
		GHUtility.PlaySound(creationSounds, Vector3.zero);
	}

	protected override void Update()
	{
		if (explosionCoolDownTimer >= 0f)
		{
			explosionCoolDownTimer -= Time.deltaTime;
		}
		if (velocityTimer <= 0f)
		{
			float sqrMagnitude = (base.gameObject.transform.position - lastDeltaPosition).sqrMagnitude;
			currentVelocity = sqrMagnitude;
			lastDeltaPosition = base.gameObject.transform.position;
			velocityTimer = VELOCITY_DELTA;
		}
		else
		{
			velocityTimer -= Time.deltaTime;
		}
	}

	protected virtual void OnTriggerEnter(Collider icollider)
	{
		if (isSlashing && (explosionCount < maximumExplosionTimes || maximumExplosionTimes == -1) && explosionCoolDownTimer <= 0f)
		{
			GameObject gameObject = icollider.gameObject;
			explosionCoolDownTimer = explosionCoolDown;
			if (gameObject.tag == "BodyPart" || !canOnlySlashBoss)
			{
				Vector3 velocity = icollider.rigidbody.velocity;
				if (velocity.y <= launchSpeed)
				{
					velocity.y = launchSpeed;
				}
				else
				{
					velocity.y += launchSpeed;
				}
				if (!gameObject.rigidbody.isKinematic)
				{
					gameObject.rigidbody.velocity = velocity;
				}
				if (GetCurrentExplosionPrefab() != null)
				{
					DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
				}
				if (gameObject.tag == "BodyPart")
				{
					GHUtility.PlaySound(collideBossSounds, base.transform.position);
					SendBossDamage(icollider);
					if (gameObject.name == "body")
					{
						if (!gameObject.rigidbody.isKinematic)
						{
							gameObject.rigidbody.velocity = velocity * 2f;
						}
					}
					else
					{
						GameObject gameObject2 = GameController.instance.currentBossRef.body.gameObject;
						if (!gameObject2.rigidbody.isKinematic)
						{
							gameObject2.rigidbody.velocity = velocity;
						}
					}
					if (showBrightLight)
					{
						foregroundController.ShowBrightLight(0.8f, 0.001f, 0.01f, 0.001f);
					}
				}
			}
		}
		icollider.enabled = false;
		icollider.enabled = true;
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
		Transform transform = base.gameObject.transform.FindChild("RedDaggerFireworks");
		if (transform != null)
		{
			fireworkPS = transform.GetComponent<ParticleEmitter>();
		}
	}

	public virtual void WeaponAction(Vector3 iTouchEndedPosition, TouchType iTouchType)
	{
		switch (iTouchType)
		{
		case TouchType.OnBegan:
		{
			startSlashPosition = iTouchEndedPosition;
			lastDeltaPosition = iTouchEndedPosition;
			Vector3 worldPos = GameController.instance.ghTool.GetWorldPos(iTouchEndedPosition);
			worldPos.x += dragOffset.x;
			worldPos.y += dragOffset.y;
			worldPos.z = -0.54f;
			if (slashingPS != null)
			{
				slashingPS.enableEmission = false;
			}
			base.gameObject.transform.position = worldPos;
			lastDeltaPosition = worldPos;
			GHUtility.PlaySound(creationSounds, worldPos);
			if (fireworkPS != null)
			{
				fireworkPS.renderer.enabled = true;
			}
			break;
		}
		case TouchType.OnMoved:
		{
			if (slashingPS != null && !slashingPS.isPlaying)
			{
				slashingPS.Play();
			}
			if (isSlashing)
			{
				if (slashingPS != null)
				{
					slashingPS.enableEmission = true;
				}
				if (fireworkPS != null)
				{
					fireworkPS.renderer.enabled = true;
				}
			}
			if (!isSlashing)
			{
				float sqrMagnitude = (iTouchEndedPosition - startSlashPosition).sqrMagnitude;
				if (sqrMagnitude > MIN_SLASH_DISTANCE)
				{
					isSlashing = true;
				}
			}
			Vector3 worldPos2 = GameController.instance.ghTool.GetWorldPos(iTouchEndedPosition);
			worldPos2.x += dragOffset.x;
			worldPos2.y += dragOffset.y;
			worldPos2.z = -0.54f;
			base.gameObject.transform.position = Vector3.Lerp(base.gameObject.transform.position, worldPos2, 0.5f);
			break;
		}
		case TouchType.OnStationary:
			isSlashing = false;
			if (fireworkPS != null)
			{
				fireworkPS.renderer.enabled = true;
			}
			break;
		case TouchType.OnEnded:
			isSlashing = false;
			lastDeltaPosition = Vector3.zero;
			base.gameObject.transform.position = new Vector3(9999f, 9999f, 9999f);
			break;
		}
	}

	public override void DragEndedOnMenuButton()
	{
		if (isSlashing)
		{
			isSlashing = false;
			lastDeltaPosition = Vector3.zero;
			base.gameObject.transform.position = new Vector3(9999f, 9999f, 9999f);
		}
	}
}
