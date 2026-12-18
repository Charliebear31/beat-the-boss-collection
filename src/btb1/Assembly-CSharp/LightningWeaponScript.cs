using UnityEngine;

public class LightningWeaponScript : WeaponScript
{
	public int maximumExplosionTimes = -1;

	public float velocityToExplode;

	public float explosionCoolDown = 0.3f;

	public bool showBrightLight;

	public float launchSpeed = 10f;

	public bool canOnlySlashBoss;

	public Vector2 dragOffset = new Vector2(0f, 0f);

	public float animationCoolDownTimer;

	public float[] animationCoolDown;

	protected Vector3 startSlashPosition;

	protected Vector3 lastDeltaPosition;

	protected ForegroundController foregroundController;

	protected float explosionCoolDownTimer;

	protected int explosionCount;

	protected bool isSlashing;

	public GameObject LightningPrefab;

	public AudioClip[] allSwingSounds;

	public GameObject BulletPrefab;

	private float swingVolume = 0.15f;

	protected override void Reset()
	{
		base.Reset();
		lastForever = true;
	}

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		foregroundController = GameObject.Find("Controllers/PlaySceneController").GetComponent<ForegroundController>();
	}

	protected override void Update()
	{
		if (explosionCoolDownTimer >= 0f)
		{
			explosionCoolDownTimer -= Time.deltaTime;
		}
		if (animationCoolDownTimer > 0f)
		{
			animationCoolDownTimer -= Time.deltaTime;
			base.collider.enabled = false;
		}
		if (isSlashing && animationCoolDownTimer <= 0f)
		{
			animationCoolDownTimer = animationCoolDown[currentLevel];
			Object.Instantiate(LightningPrefab, base.transform.position, Quaternion.identity);
			GHUtility.PlaySound(Sound.soundLightning1);
			base.collider.enabled = true;
		}
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
	}

	private void HitObject(Vector3 iAimPosition)
	{
		GameObject gameObject = Object.Instantiate(BulletPrefab, base.transform.position, Quaternion.identity) as GameObject;
		WeaponScript component = gameObject.GetComponent<WeaponScript>();
		component.willDetonateOtherObjects = willDetonateOtherObjects;
		gameObject.transform.position = iAimPosition;
		component.InitialLaunch(iAimPosition, 800f);
	}

	protected virtual void OnTriggerEnter(Collider collider)
	{
		if (collider.rigidbody == null)
		{
			return;
		}
		if (isSlashing && (explosionCount < maximumExplosionTimes || maximumExplosionTimes == -1) && explosionCoolDownTimer <= 0f)
		{
			GameObject gameObject = collider.gameObject;
			explosionCoolDownTimer = explosionCoolDown;
			Vector3 velocity = collider.rigidbody.velocity;
			if (velocity.y <= launchSpeed)
			{
				velocity.y = launchSpeed;
			}
			else
			{
				velocity.y += launchSpeed;
			}
			if (velocity.y != 0f && gameObject.rigidbody != null && !gameObject.rigidbody.isKinematic)
			{
				gameObject.rigidbody.velocity = velocity;
			}
			if (gameObject.tag == "BodyPart")
			{
				SendBossDamage(collider);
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
				if (GetCurrentExplosionPrefab() != null)
				{
					DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, collider.transform.position);
				}
				if (showBrightLight)
				{
					foregroundController.ShowBrightLight(1f, 0.001f, 0.05f, 0.001f);
				}
			}
			else
			{
				HitObject(collider.transform.position);
			}
		}
		collider.enabled = false;
		collider.enabled = true;
	}

	public virtual void WeaponAction(Vector3 iTouchEndedPosition, TouchType iTouchType)
	{
		bool flag = false;
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			isSlashing = true;
			flag = true;
			break;
		case TouchType.OnMoved:
		case TouchType.OnStationary:
			flag = true;
			break;
		case TouchType.OnEnded:
			isSlashing = false;
			break;
		}
		if (flag)
		{
			Vector3 worldPos = GameController.instance.ghTool.GetWorldPos(iTouchEndedPosition);
			worldPos.x += dragOffset.x;
			worldPos.y = -2.7f;
			worldPos.y += dragOffset.y;
			worldPos.z = -0.54f;
			base.gameObject.transform.position = worldPos;
		}
	}

	public override void DragEndedOnMenuButton()
	{
		isSlashing = false;
	}
}
