using UnityEngine;

public class ClawWeaponScript : WeaponScript
{
	public int maximumExplosionTimes = -1;

	public float velocityToExplode;

	public float[] explosionCoolDown = new float[3] { 0.2f, 0.15f, 0.1f };

	public bool showBrightLight;

	public float launchSpeed = 10f;

	public bool canOnlySlashBoss;

	public Vector2 dragOffset = new Vector2(0f, 0f);

	public float animationCoolDownTimer;

	public float[] animationCoolDown = new float[3] { 0.6f, 0.45f, 0.3f };

	protected Vector3 startSlashPosition;

	protected Vector3 lastDeltaPosition;

	protected ForegroundController foregroundController;

	protected float explosionCoolDownTimer;

	protected int explosionCount;

	protected bool isSlashing;

	public GameObject ClawPrefab;

	public AudioClip[] allSwingSounds;

	public GameObject BulletPrefab;

	private float swingVolume = 0.3f;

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
		GHUtility.PlaySound(creationSounds, Vector3.zero);
	}

	protected override void Update()
	{
		if (!isSlashing)
		{
			return;
		}
		if (explosionCoolDownTimer >= 0f)
		{
			explosionCoolDownTimer -= Time.deltaTime;
		}
		if (animationCoolDownTimer >= 0f)
		{
			animationCoolDownTimer -= Time.deltaTime;
			return;
		}
		animationCoolDownTimer = animationCoolDown[currentLevel];
		Object.Instantiate(ClawPrefab, base.transform.position, Quaternion.identity);
		if (Random.value < 0.5f)
		{
			GHUtility.PlaySound(Sound.soundKnifeCreation1, base.transform.position, swingVolume);
		}
		else
		{
			GHUtility.PlaySound(Sound.soundKnifeCreation2, base.transform.position, swingVolume);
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
		gameObject.transform.position = new Vector3(base.transform.position.x, base.transform.position.y, -0.48f);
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
			explosionCoolDownTimer = explosionCoolDown[currentLevel];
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
				GHUtility.PlaySound(collideBossSounds, base.transform.position);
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
				GHUtility.PlaySound(collideWallSounds, base.transform.position);
			}
		}
		collider.enabled = false;
		collider.enabled = true;
	}

	public virtual void WeaponAction(Vector3 iTouchEndedPosition, TouchType iTouchType)
	{
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			isSlashing = true;
			break;
		case TouchType.OnMoved:
		case TouchType.OnStationary:
		{
			Vector3 worldPos = GameController.instance.ghTool.GetWorldPos(iTouchEndedPosition);
			worldPos.x += dragOffset.x;
			worldPos.y += dragOffset.y;
			worldPos.z = -0.54f;
			base.gameObject.transform.position = Vector3.Lerp(base.gameObject.transform.position, worldPos, 0.5f);
			break;
		}
		case TouchType.OnEnded:
			MonoBehaviour.print("touch ended");
			isSlashing = false;
			break;
		}
	}

	public override void DragEndedOnMenuButton()
	{
		isSlashing = false;
	}
}
