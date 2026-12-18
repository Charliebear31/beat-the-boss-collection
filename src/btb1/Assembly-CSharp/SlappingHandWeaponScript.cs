using UnityEngine;

public class SlappingHandWeaponScript : SlashWeaponScript
{
	public float MIN_VELOCITY_TO_FLIP = 4f;

	private float lastX;

	private bool isMovingRight;

	private bool isflippedLeft = true;

	public tk2dSprite imageSprite;

	private float velocity;

	private int slapCount;

	private int SlAP_DIZZY_COUNT = 20;

	protected override void Start()
	{
		base.Start();
		float num = 1f;
		if (currentLevel == 0)
		{
			num = 0.5f;
		}
		else if (currentLevel == 1)
		{
			num = 0.75f;
		}
		base.transform.localScale = new Vector3(num, num, 1f);
	}

	protected override void Update()
	{
		base.Update();
		float num = (velocity = (lastX - base.transform.position.x) / Time.deltaTime);
		if (Mathf.Abs(num) > MIN_VELOCITY_TO_FLIP)
		{
			if (num > 0f)
			{
				isMovingRight = false;
			}
			else
			{
				isMovingRight = true;
			}
			Vector3 localScale = base.transform.localScale;
			if (isMovingRight)
			{
				if (!isflippedLeft)
				{
					int spriteIdByName = imageSprite.GetSpriteIdByName("slappingHand");
					if (spriteIdByName > 0)
					{
						imageSprite.spriteId = spriteIdByName;
					}
					isflippedLeft = true;
				}
				localScale.x = 1f;
			}
			else if (isflippedLeft)
			{
				isflippedLeft = false;
				int spriteIdByName2 = imageSprite.GetSpriteIdByName("slappingHand2");
				if (spriteIdByName2 > 0)
				{
					imageSprite.spriteId = spriteIdByName2;
				}
			}
			base.transform.localScale = localScale;
		}
		lastX = base.transform.position.x;
	}

	protected override void OnTriggerEnter(Collider collider)
	{
		if (Mathf.Abs(velocity) < 10f || !isSlashing || (explosionCount >= maximumExplosionTimes && maximumExplosionTimes != -1) || !(explosionCoolDownTimer <= 0f))
		{
			return;
		}
		GameObject gameObject = collider.gameObject;
		explosionCoolDownTimer = explosionCoolDown;
		if (!(gameObject.tag == "BodyPart") && canOnlySlashBoss)
		{
			return;
		}
		bool flag = false;
		if (gameObject.transform.position.x < 0f)
		{
			flag = true;
		}
		Vector3 vector = collider.rigidbody.velocity;
		if (flag)
		{
			if (vector.x <= launchSpeed)
			{
				vector.x = launchSpeed;
			}
			else
			{
				vector.x += launchSpeed;
			}
		}
		else if (vector.x >= -1f * launchSpeed)
		{
			vector.x = -1f * launchSpeed;
		}
		else
		{
			vector.x -= launchSpeed;
		}
		if (!gameObject.rigidbody.isKinematic)
		{
			gameObject.rigidbody.velocity = vector;
		}
		if (GetCurrentExplosionPrefab() != null)
		{
			DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
		}
		if (!(gameObject.tag == "BodyPart"))
		{
			return;
		}
		MonoBehaviour.print("velo:" + velocity);
		GHUtility.PlaySound(collideBossSounds, base.transform.position);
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
			if (!gameObject2.rigidbody.isKinematic)
			{
				gameObject2.rigidbody.velocity = vector;
			}
		}
		if (GameController.instance.currentBossRef != null && GameController.instance.currentBossRef.bossState != 0 && GameController.instance.currentBossRef.bossState != BossState.Recovering)
		{
			SendBossDamage(collider);
			if (showBrightLight)
			{
				foregroundController.ShowBrightLight(1f, 0.001f, 0.05f, 0.001f);
			}
			slapCount++;
			MonoBehaviour.print("slapCount" + slapCount);
			if (slapCount % SlAP_DIZZY_COUNT == SlAP_DIZZY_COUNT - 1)
			{
				new MessageMakeBossDizzy();
				new MessageCreateCoins((currentLevel + 1) * 4);
			}
		}
	}
}
