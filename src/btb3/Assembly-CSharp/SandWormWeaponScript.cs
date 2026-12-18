using System.Collections;
using UnityEngine;

public class SandWormWeaponScript : WeaponScript
{
	protected Vector3 punchToPos = Vector3.zero;

	protected GameObject floor;

	public float depthUnderGround = 1f;

	public float heightAboveGround = 0.8f;

	public float xOffsetAmount = 2f;

	public GameObject outOfGroundPS;

	public GameObject backToGroundPS;

	public GameObject flyAwayPS;

	public AudioClip flyawayBossSound;

	public AudioClip flyawayTingSound;

	public AudioClip impactScreenSound;

	public GameObject screenCrack;

	public GameObject disappearTwinklePS;

	public GameObject mouthSpriteFront;

	public GameObject mouthSpriteFront_custom;

	public GameObject mouthSpriteBack;

	public GameObject mouthSpriteBack_custom;

	public GameObject bloodPS;

	public bool canAttack = true;

	public int hitCount;

	public int maxHitCount = 10;

	private bool isCollidedBoss;

	private Vector3 initialWormPos;

	public AudioClip EarthquakeSound;

	private AudioSource quakeSound;

	protected FixedJoint wormBossJoint;

	public StageID[] outdoorStages = new StageID[2]
	{
		StageID.Tibet,
		StageID.Russia
	};

	public float inTime = 0.2f;

	public float hangTime = 0.1f;

	public float outTime = 1.5f;

	public override void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
	{
		if (EarthquakeSound != null)
		{
			quakeSound = SoundManager.instance.PlaySound(EarthquakeSound);
		}
		if (mouthSpriteBack != null && mouthSpriteFront != null)
		{
			GHTool.SwitchImageTo(mouthSpriteBack, "SandWormOpenBack");
			GHTool.SwitchImageTo(mouthSpriteFront, "SandWormOpenFront");
			GHTool.SwitchImageTo(mouthSpriteFront_custom, "SandWormOpenFront_outline");
		}
		PlayScene.instance.mainCameraScript.shakeCamera(0.0515f, 0.002f);
		Vector3 position = iWeaponPosition;
		if (weaponInFrontOfBoss)
		{
			position.z = -0.58000004f;
		}
		else
		{
			position.z = -0.48f;
		}
		floor = PlayScene.instance.GetCurrentStage().bottomWall;
		position.y = floor.transform.position.y - depthUnderGround;
		position.x += (Random.value - 0.5f) * xOffsetAmount;
		theTransform.position = position;
		initialWormPos = position;
		punchToPos = iWeaponPosition;
		punchToPos.z = position.z;
		punchToPos.y = floor.transform.position.y + floor.GetComponent<BoxCollider>().size.y / 2f + heightAboveGround;
		Quaternion rotation = Quaternion.LookRotation(punchToPos - base.transform.position, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		base.transform.rotation = rotation;
		base.weaponLevelInInt = iWeaponLevel;
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			base.transform.localScale = Vector3.one * PlayScene.instance.mainCamera.orthographicSize;
		}
		doPunch();
	}

	public void doPunch()
	{
		StartCoroutine(punchEnum(inTime, hangTime, outTime));
	}

	protected void AttachBossToWorm()
	{
		float num = 0.1f;
		BossScript boss = PlayScene.instance.GetBoss();
		Vector3 position = boss.head.transform.position;
		boss.head.transform.position = new Vector3(theTransform.position.x, theTransform.position.y + 2f * num, position.z);
		Quaternion identity = Quaternion.identity;
		identity.eulerAngles = new Vector3(0f, 0f, 180f);
		boss.head.transform.rotation = identity;
		boss.head.GetComponent<Collider>().isTrigger = true;
		wormBossJoint = base.gameObject.AddComponent<FixedJoint>();
		wormBossJoint.connectedBody = boss.head.GetComponent<Rigidbody>();
		wormBossJoint.breakForce = 1000f;
		PlayScene.instance.GetBoss().PlayOuchAction();
		StartCoroutine(DelayDestroyJointHead(0.7f));
	}

	protected IEnumerator DelayDestroyJointHead(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		if (wormBossJoint != null)
		{
			wormBossJoint.breakForce = 10f;
			wormBossJoint = null;
		}
		BossScript BS = PlayScene.instance.GetBoss();
		if (BS != null)
		{
			BS.head.GetComponent<Collider>().isTrigger = false;
		}
	}

	protected IEnumerator punchEnum(float durationIn, float hangtime, float durationOut)
	{
		Vector3 originalPos = base.gameObject.transform.position;
		PlayScene.instance.InstantiateManagedGO(outOfGroundPS, exitGroundPoint(originalPos, punchToPos), Quaternion.identity);
		GHTool.MoveTo(base.gameObject, punchToPos, durationIn);
		yield return new WaitForSeconds(durationIn);
		PlayScene.instance.InstantiateManagedGO(backToGroundPS, exitGroundPoint(originalPos, punchToPos), Quaternion.identity);
		hasCollided = true;
		yield return new WaitForSeconds(hangtime);
		GetComponent<Collider>().enabled = false;
		if (isCollidedBoss)
		{
			isCollidedBoss = false;
			AttachBossToWorm();
			yield return new WaitForSeconds(10f);
		}
		GHTool.MoveTo(base.gameObject, originalPos, durationOut);
		if (EarthquakeSound != null)
		{
			StartCoroutine("FadeEarthquakeSound");
		}
		yield return new WaitForSeconds(durationOut);
	}

	protected Vector3 exitGroundPoint(Vector3 orig, Vector3 dest)
	{
		Vector3 zero = Vector3.zero;
		zero.z = orig.z - 0.01f;
		zero.y = -0.1f + floor.transform.position.y + floor.GetComponent<BoxCollider>().size.y / 2f;
		zero.x = orig.x + (dest - orig).x / 2f;
		return zero;
	}

	protected bool isOutdoors()
	{
		StageID currentStageID = PlayScene.instance.GetCurrentStageID();
		for (int i = 0; i < outdoorStages.Length; i++)
		{
			if (currentStageID == outdoorStages[i])
			{
				return true;
			}
		}
		return false;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (hasCollided)
		{
			return;
		}
		isCollidedBoss = true;
		if (bloodPS != null)
		{
			bloodPS.SetActive(value: true);
		}
		GameObject gameObject = null;
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			StartCoroutine(changeSprite());
			gameObject = GetExplosionPrefabOnBoss();
			if (collideBossSounds != null)
			{
				SoundManager.instance.PlaySound(collideBossSounds, iCollision.transform.position);
			}
			SendBossDamage(iCollision);
			hasCollided = true;
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollision.contacts[0].point);
		}
	}

	public IEnumerator changeSprite()
	{
		yield return new WaitForSeconds(0.13f);
		if (mouthSpriteBack != null && mouthSpriteFront != null)
		{
			GHTool.SwitchImageTo(mouthSpriteBack, "SandWormClosedBack");
			GHTool.SwitchImageTo(mouthSpriteFront, "SandWormClosedFront");
			GHTool.SwitchImageTo(mouthSpriteFront_custom, "SandWormClosedFront_outline");
			weaponCustomizationSprites[0].SetSkin(currentSkin);
			weaponCustomizationSprites[0].SetSkin(currentSkin);
		}
	}

	private IEnumerator FadeEarthquakeSound()
	{
		for (int i = 0; i < 10; i++)
		{
			if ((bool)quakeSound)
			{
				quakeSound.volume *= 0.8f;
			}
			yield return new WaitForSeconds(0.2f);
		}
	}

	protected IEnumerator resetHasCollided(float time)
	{
		yield return new WaitForSeconds(time);
		hasCollided = false;
	}
}
