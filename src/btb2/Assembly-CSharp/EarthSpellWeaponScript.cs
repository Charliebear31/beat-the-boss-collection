using System.Collections;
using UnityEngine;

public class EarthSpellWeaponScript : WeaponScript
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

	public StageID[] outdoorStages = new StageID[3]
	{
		StageID.HauntedHouse,
		StageID.Playground,
		StageID.Arcade
	};

	public float inTime = 0.2f;

	public float hangTime = 0.1f;

	public float outTime = 0.5f;

	public override void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
	{
		Vector3 position = iWeaponPosition;
		if (weaponInFrontOfBoss)
		{
			position.z = -0.54f;
		}
		else
		{
			position.z = -0.48f;
		}
		floor = PlayScene.instance.GetCurrentStage().bottomWall;
		position.y = floor.transform.position.y - depthUnderGround;
		position.x += (Random.value - 0.5f) * xOffsetAmount;
		theTransform.position = position;
		punchToPos = iWeaponPosition;
		punchToPos.z = position.z;
		punchToPos.y = floor.transform.position.y + floor.GetComponent<BoxCollider>().size.y / 2f + heightAboveGround;
		Quaternion rotation = Quaternion.LookRotation(punchToPos - base.transform.position, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		base.transform.rotation = rotation;
		base.weaponLevelInInt = 0;
		if (iWeaponLevel == 1)
		{
			base.weaponLevelInInt = 1;
		}
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			base.transform.localScale = Vector3.one * PlayScene.instance.mainCamera.orthographicSize;
		}
		SetAlternateImage();
	}

	protected override void SetAlternateImage()
	{
		float num = Random.value;
		int num2 = alternateImagePercentage.Length;
		int num3 = 1;
		if (alternateImageRestrictedByLevel && !GameModel.IsRatedR() && base.weaponLevelInInt < num3 && num2 > base.weaponLevelInInt)
		{
			num2 = base.weaponLevelInInt;
		}
		for (int i = 0; i < num2; i++)
		{
			if (num > alternateImagePercentage[i] * ((!GameModel.IsRatedR()) ? 1f : ((float)(base.weaponLevelInInt + 1))))
			{
				num -= alternateImagePercentage[i];
				continue;
			}
			tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
			if (component != null && i < alternateImageNames.Length && alternateImageNames[i] != null && alternateImageNames[i].Trim() != string.Empty)
			{
				int spriteIdByName = component.GetSpriteIdByName(alternateImageNames[i]);
				if (spriteIdByName > 0)
				{
					component.spriteId = spriteIdByName;
					base.gameObject.name = base.gameObject.name + "_" + alternateImageNames[i];
					alternateImageIndex = i;
				}
			}
			break;
		}
	}

	public void doPunch()
	{
		StartCoroutine(punchEnum(inTime, hangTime, outTime));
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
		base.collider.enabled = false;
		GHTool.MoveTo(base.gameObject, originalPos, durationOut);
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
		if (!hasCollided && iCollision.gameObject.tag == GHConst.TAG_BODY_PART && PlayScene.instance.GetCurrentBoss().currentHP <= damage[base.weaponLevelInInt] && !PlayScene.instance.GetCurrentBoss().IsBossDead() && !PlayScene.instance.GetCurrentBoss().isBossDrasticEffect)
		{
			hasCollided = true;
			PlayScene.instance.GetCurrentBoss().isBossDrasticEffect = true;
			GHTool.PlaySound(collideBossSounds, base.transform.position);
			SendBossDamage(iCollision.gameObject.GetComponent<BodyPart>());
			if (explosionPSOnBossPrefab[base.weaponLevelInInt] != null)
			{
				DoExplosion(GetExplosionPrefabOnBoss(), explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollision.contacts[0].point);
			}
			if (!isOutdoors())
			{
				StartCoroutine(WaitAndMakeBossFlyForward());
			}
			else
			{
				StartCoroutine(WaitAndMakeBossFly());
			}
		}
		if (!hasCollided)
		{
			GameObject gameObject = null;
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				gameObject = GetExplosionPrefabOnBoss();
				GHTool.PlaySound(collideBossSounds, iCollision.transform.position);
				SendBossDamage(iCollision);
				hasCollided = true;
				StartCoroutine(resetHasCollided(0.02f));
				DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollision.contacts[0].point);
			}
		}
	}

	protected IEnumerator resetHasCollided(float time)
	{
		yield return new WaitForSeconds(time);
		hasCollided = false;
	}

	protected IEnumerator WaitAndMakeBossFly()
	{
		base.collider.enabled = false;
		float totalDamage = 5f;
		float coins = 15f;
		float duration = 0.15f;
		int maxSpins = 7;
		BossScript bossScript = PlayScene.instance.GetBoss();
		Vector3 xOffset = new Vector3(bossScript.body.transform.localPosition.x + ((!(bossScript.body.transform.localPosition.x < 0f)) ? (Random.value * -0.4f) : (Random.value * 0.4f)), 0f, 0f);
		bossScript.body.rigidbody.isKinematic = true;
		bossScript.head.rigidbody.isKinematic = true;
		bossScript.leftFoot.rigidbody.isKinematic = true;
		bossScript.rightFoot.rigidbody.isKinematic = true;
		bossScript.leftHand.rigidbody.isKinematic = true;
		bossScript.rightHand.rigidbody.isKinematic = true;
		bossScript.head.transform.parent = bossScript.body.transform;
		bossScript.leftFoot.transform.parent = bossScript.body.transform;
		bossScript.rightFoot.transform.parent = bossScript.body.transform;
		bossScript.leftHand.transform.parent = bossScript.body.transform;
		bossScript.rightHand.transform.parent = bossScript.body.transform;
		bossScript.head.collider.isTrigger = true;
		bossScript.body.collider.isTrigger = true;
		bossScript.leftFoot.collider.isTrigger = true;
		bossScript.rightFoot.collider.isTrigger = true;
		bossScript.leftHand.collider.isTrigger = true;
		bossScript.rightHand.collider.isTrigger = true;
		if (flyAwayPS != null)
		{
			GameObject buttSmoke = Object.Instantiate(flyAwayPS, bossScript.body.transform.position + Vector3.forward * 0.01f, Quaternion.identity) as GameObject;
			buttSmoke.transform.parent = bossScript.body.transform;
		}
		if (flyawayBossSound != null)
		{
			GHTool.PlaySound(flyawayBossSound);
		}
		GHTool.MoveTo(bossScript.body.gameObject, xOffset * 0.5f + Vector3.up * 2f, duration * (float)maxSpins);
		GHTool.ScaleTo(bossScript.body.gameObject, Vector3.one * 0.75f, duration * (float)maxSpins);
		bossScript.AttackBoss(totalDamage, coins, WoundID.Bruise, WeaponID.SmashHammer, bossScript.head);
		for (int j = 0; j < maxSpins; j++)
		{
			GHTool.RotateBy(bossScript.body.gameObject, new Vector3(Random.Range(-0.4f, 0.4f), -0.3f, 270f), duration);
			yield return new WaitForSeconds(duration);
		}
		GHTool.MoveTo(bossScript.body.gameObject, xOffset * 0.5f + Vector3.up * 0.65f, duration * (float)maxSpins);
		GHTool.ScaleTo(bossScript.body.gameObject, Vector3.one * 0f, duration * (float)maxSpins);
		for (int i = 0; i < maxSpins; i++)
		{
			GHTool.RotateBy(bossScript.body.gameObject, new Vector3(Random.Range(-0.4f, 0.4f), -0.3f, 270f), duration);
			yield return new WaitForSeconds(duration);
		}
		if (disappearTwinklePS != null)
		{
			PlayScene.instance.InstantiateManagedGO(disappearTwinklePS, bossScript.body.transform.position, Quaternion.identity);
		}
		if (flyawayTingSound != null)
		{
			GHTool.PlaySound(flyawayTingSound);
		}
		yield return new WaitForSeconds(2f);
		GHTool.RotateTo(bossScript.body.gameObject, Vector3.zero, 0.05f);
		GHTool.ScaleTo(bossScript.body.gameObject, Vector3.one, 0.05f);
		yield return new WaitForSeconds(0.051f);
		while (bossScript.body.gameObject.transform.localScale != Vector3.one)
		{
			yield return new WaitForSeconds(0.051f);
			bossScript.body.gameObject.transform.localScale = Vector3.one;
		}
		bossScript.body.rigidbody.isKinematic = false;
		bossScript.head.rigidbody.isKinematic = false;
		bossScript.leftFoot.rigidbody.isKinematic = false;
		bossScript.rightFoot.rigidbody.isKinematic = false;
		bossScript.leftHand.rigidbody.isKinematic = false;
		bossScript.rightHand.rigidbody.isKinematic = false;
		bossScript.head.transform.parent = bossScript.transform;
		bossScript.leftFoot.transform.parent = bossScript.transform;
		bossScript.rightFoot.transform.parent = bossScript.transform;
		bossScript.leftHand.transform.parent = bossScript.transform;
		bossScript.rightHand.transform.parent = bossScript.transform;
		bossScript.head.collider.isTrigger = false;
		bossScript.body.collider.isTrigger = false;
		bossScript.leftFoot.collider.isTrigger = false;
		bossScript.rightFoot.collider.isTrigger = false;
		bossScript.leftHand.collider.isTrigger = false;
		bossScript.rightHand.collider.isTrigger = false;
		base.collider.enabled = true;
		PlayScene.instance.GetCurrentBoss().isBossDrasticEffect = false;
	}

	protected IEnumerator WaitAndMakeBossFlyForward()
	{
		base.collider.enabled = false;
		float totalDamage = 3f;
		float coins = 15f;
		float duration = 0.2f;
		int maxSpins = 4;
		BossScript bossScript = PlayScene.instance.GetBoss();
		bossScript.head.rigidbody.isKinematic = true;
		bossScript.leftFoot.rigidbody.isKinematic = true;
		bossScript.rightFoot.rigidbody.isKinematic = true;
		bossScript.leftHand.rigidbody.isKinematic = true;
		bossScript.rightHand.rigidbody.isKinematic = true;
		bossScript.head.transform.parent = bossScript.body.transform;
		bossScript.leftFoot.transform.parent = bossScript.body.transform;
		bossScript.rightFoot.transform.parent = bossScript.body.transform;
		bossScript.leftHand.transform.parent = bossScript.body.transform;
		bossScript.rightHand.transform.parent = bossScript.body.transform;
		bossScript.head.collider.isTrigger = true;
		bossScript.body.collider.isTrigger = true;
		bossScript.leftFoot.collider.isTrigger = true;
		bossScript.rightFoot.collider.isTrigger = true;
		bossScript.leftHand.collider.isTrigger = true;
		bossScript.rightHand.collider.isTrigger = true;
		if (flyAwayPS != null)
		{
			GameObject buttSmoke = Object.Instantiate(flyAwayPS, bossScript.body.transform.position + Vector3.forward * 0.01f, Quaternion.identity) as GameObject;
			buttSmoke.transform.parent = bossScript.body.transform;
		}
		if (flyawayBossSound != null)
		{
			GHTool.PlaySound(flyawayBossSound);
		}
		Vector3 hairLocalPoss = bossScript.head.hairGO.transform.localPosition;
		float x = Random.Range(-0.8f, 0.8f);
		GHTool.MoveTo(bossScript.body.gameObject, new Vector3(x, 2.9f, 0f), duration * (float)maxSpins);
		GHTool.ScaleTo(bossScript.body.gameObject, new Vector3(1.4f, 1.4f, 1.4f), duration * (float)maxSpins);
		for (int k = 0; k < maxSpins; k++)
		{
			GHTool.RotateBy(bossScript.body.gameObject, new Vector3(0f, 0f, 270f), duration);
			yield return new WaitForSeconds(duration);
		}
		GHTool.MoveTo(bossScript.body.gameObject, new Vector3(0f, 0f, 0f), duration * (float)maxSpins);
		GHTool.ScaleTo(bossScript.body.gameObject, new Vector3(2f, 2f, 2f), duration * (float)maxSpins);
		for (int j = 0; j < maxSpins; j++)
		{
			GHTool.RotateBy(bossScript.body.gameObject, new Vector3(Random.Range(-0.4f, 0.4f), -0.3f, 270f), duration);
			yield return new WaitForSeconds(duration);
		}
		GameObject crack = null;
		if (screenCrack != null)
		{
			crack = Object.Instantiate(screenCrack, new Vector3(bossScript.body.transform.position.x, bossScript.body.transform.position.y, PlayScene.instance.mainCamera.nearClipPlane), Quaternion.identity) as GameObject;
		}
		if (crack != null)
		{
			crack.transform.Rotate(Vector3.forward * Random.Range(0f, 360f));
		}
		PlayScene.instance.mainCameraScript.shakeCamera(0.3f, 0.03f);
		GHTool.PlaySound(impactScreenSound);
		bossScript.body.rigidbody.constraints = RigidbodyConstraints.FreezeAll;
		yield return new WaitForSeconds(0.7f);
		GHTool.PlaySound(impactScreenSound);
		bossScript.body.rigidbody.constraints = (RigidbodyConstraints)56;
		GHTool.MoveTo(bossScript.body.gameObject, new Vector3(x, -0.2f, 0f), duration * (float)maxSpins);
		GHTool.ScaleTo(bossScript.body.gameObject, new Vector3(1f, 1f, 1f), duration * (float)maxSpins);
		for (int i = 0; i < maxSpins; i++)
		{
			GHTool.RotateBy(bossScript.body.gameObject, new Vector3(0f, 0f, 270f), duration);
			yield return new WaitForSeconds(duration);
		}
		bossScript.body.rigidbody.isKinematic = false;
		bossScript.head.rigidbody.isKinematic = false;
		bossScript.leftFoot.rigidbody.isKinematic = false;
		bossScript.rightFoot.rigidbody.isKinematic = false;
		bossScript.leftHand.rigidbody.isKinematic = false;
		bossScript.rightHand.rigidbody.isKinematic = false;
		bossScript.head.transform.parent = bossScript.transform;
		bossScript.leftFoot.transform.parent = bossScript.transform;
		bossScript.rightFoot.transform.parent = bossScript.transform;
		bossScript.leftHand.transform.parent = bossScript.transform;
		bossScript.rightHand.transform.parent = bossScript.transform;
		bossScript.head.collider.isTrigger = false;
		bossScript.body.collider.isTrigger = false;
		bossScript.leftFoot.collider.isTrigger = false;
		bossScript.rightFoot.collider.isTrigger = false;
		bossScript.leftHand.collider.isTrigger = false;
		bossScript.rightHand.collider.isTrigger = false;
		bossScript.head.hairGO.transform.localPosition = hairLocalPoss;
		base.collider.enabled = true;
		PlayScene.instance.GetCurrentBoss().isBossDrasticEffect = false;
	}
}
