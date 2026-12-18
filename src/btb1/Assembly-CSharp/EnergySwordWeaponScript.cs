using UnityEngine;

public class EnergySwordWeaponScript : SlashWeaponScript
{
	public float activeSpeed = 0.25f;

	private GameObject glowGO;

	private float lastX;

	private float velocity;

	public float MIN_VELOCITY_TO_FLIP = 4f;

	private float initialAngle;

	private float MAX_ANGLE = 50f;

	protected override void Start()
	{
		base.Start();
		glowGO = base.gameObject.transform.GetChild(2).gameObject;
		activeEnergySword();
	}

	public override void WeaponAction(Vector3 iTouchEndedPosition, TouchType iTouchType)
	{
		if (iTouchType == TouchType.OnBegan)
		{
		}
		base.WeaponAction(iTouchEndedPosition, iTouchType);
	}

	private void activeEnergySword()
	{
		MonoBehaviour.print("currnet lvl" + currentLevel);
		if (currentLevel > 0)
		{
			int num = 0;
			if (currentLevel == 1)
			{
				num = Random.Range(1, 3);
			}
			else if (currentLevel == 2)
			{
				num = Random.Range(1, 6);
			}
			tk2dSprite component = glowGO.GetComponent<tk2dSprite>();
			if ((bool)component)
			{
				component.spriteId = component.GetSpriteIdByName("energySwordGlow" + num);
			}
		}
		extendSword(base.gameObject.transform.GetChild(0).gameObject);
		extendSword(glowGO);
	}

	private void extendSword(GameObject go)
	{
		GHUtility.Scale(go, new Vector3(1f, 0f, -1f), new Vector3(1f, 1f, -1f), activeSpeed);
		GHUtility.Move(go, new Vector3(0f, 0f, -1f), new Vector3(0f, 0.775f, -1f), activeSpeed);
	}

	protected override void OnTriggerEnter(Collider collider)
	{
		if (isSlashing && (explosionCount < maximumExplosionTimes || maximumExplosionTimes == -1) && explosionCoolDownTimer <= 0f)
		{
			GameObject gameObject = collider.gameObject;
			explosionCoolDownTimer = explosionCoolDown;
			if (gameObject.tag == "BodyPart" || !canOnlySlashBoss)
			{
				Vector3 vector = collider.rigidbody.velocity;
				if (vector.y <= launchSpeed)
				{
					vector.y = launchSpeed;
				}
				else
				{
					vector.y += launchSpeed;
				}
				if (!gameObject.rigidbody.isKinematic)
				{
					gameObject.rigidbody.velocity = vector;
				}
				if (GetCurrentExplosionPrefab() != null)
				{
					DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, gameObject.transform.position);
				}
				if (gameObject.tag == "BodyPart")
				{
					GHUtility.PlaySound(collideBossSounds, base.transform.position);
					SendBossDamage(collider);
					if (gameObject.name == "body")
					{
						if (!gameObject.rigidbody.isKinematic)
						{
							gameObject.rigidbody.velocity = vector * 2f;
						}
					}
					else
					{
						GameObject gameObject2 = GameController.instance.currentBossRef.body.gameObject;
						gameObject2.rigidbody.velocity = vector;
					}
					if (showBrightLight)
					{
						foregroundController.ShowBrightLight(0.8f, 0.001f, 0.01f, 0.001f);
					}
				}
			}
		}
		collider.enabled = false;
		collider.enabled = true;
	}

	protected override void Update()
	{
		base.Update();
		float f = (velocity = (lastX - base.transform.position.x) / Time.deltaTime);
		if (velocity > MAX_ANGLE)
		{
			velocity = MAX_ANGLE;
		}
		else if (velocity < 0f - MAX_ANGLE)
		{
			velocity = 0f - MAX_ANGLE;
		}
		if (Mathf.Abs(f) > MIN_VELOCITY_TO_FLIP)
		{
			lastX = base.transform.position.x;
			base.transform.Rotate(new Vector3(0f, 0f, 1f), velocity);
		}
	}
}
