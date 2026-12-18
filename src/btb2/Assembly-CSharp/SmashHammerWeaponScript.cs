using System.Collections;
using UnityEngine;

public class SmashHammerWeaponScript : SlashWeaponScript
{
	public float swingTime = 1f;

	public float swingAngle = 75f;

	protected float swingTimer = -1f;

	protected bool swingingRight;

	public AudioClip swingSound;

	public GameObject flyAwayPS;

	public AudioClip flyawayBossSound;

	public AudioClip flyawayTingSound;

	public AudioClip impactScreenSound;

	public GameObject screenCrack;

	public StageID[] outdoorStages = new StageID[3]
	{
		StageID.HauntedHouse,
		StageID.Playground,
		StageID.Arcade
	};

	public float specialHitChance = 0.02f;

	public int hitsToSpecial = 20;

	protected int hitCount;

	public GameObject disappearTwinklePS;

	protected override void Update()
	{
		base.Update();
		if (swingingRight)
		{
			swingTimer += Time.deltaTime;
			if (swingTimer >= swingTime)
			{
				swingingRight = false;
				swingTimer = swingTime;
				if (swingSound != null)
				{
					GHTool.PlaySound(swingSound, base.transform.position);
				}
				if (GetExplosionPrefabOnWall() != null)
				{
					PlayScene.instance.InstantiateManagedGO(GetExplosionPrefabOnWall(), base.transform.position, base.transform.rotation);
				}
			}
			float num = swingTimer / swingTime * swingAngle;
			base.transform.RotateAround(base.transform.position + base.transform.rotation * (Vector3.down * dragOffset.y), Vector3.forward, num - base.transform.rotation.eulerAngles.z);
			return;
		}
		swingTimer -= Time.deltaTime;
		if (swingTimer <= 0f - swingTime)
		{
			swingingRight = true;
			swingTimer = 0f - swingTime;
			if (swingSound != null)
			{
				GHTool.PlaySound(swingSound, base.transform.position);
			}
			if (GetExplosionPrefabOnWall() != null)
			{
				PlayScene.instance.InstantiateManagedGO(GetExplosionPrefabOnWall(), base.transform.position, base.transform.rotation);
			}
		}
		float num2 = swingTimer / swingTime * swingAngle;
		base.transform.RotateAround(base.transform.position + base.transform.rotation * (Vector3.down * dragOffset.y), Vector3.forward, num2 - base.transform.rotation.eulerAngles.z);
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

	public override void DoSlash(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos)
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
		Vector3 to = iEndedPos;
		to.z = -0.54f;
		Vector3 vector = new Vector3(dragOffset.x, dragOffset.y, 0f);
		to += base.transform.rotation * dragOffset;
		base.gameObject.transform.position = Vector3.Lerp(base.gameObject.transform.position, to, 0.5f);
	}

	protected override void OnTriggerEnter(Collider icollider)
	{
		if (explosionCoolDownTimer <= 0f && icollider.gameObject.tag == GHConst.TAG_BODY_PART && PlayScene.instance.GetCurrentBoss().currentHP <= damage[base.weaponLevelInInt] && !PlayScene.instance.GetCurrentBoss().IsBossDead() && !PlayScene.instance.GetCurrentBoss().isBossDrasticEffect)
		{
			PlayScene.instance.GetCurrentBoss().isBossDrasticEffect = true;
			explosionCoolDownTimer = explosionCoolDown;
			GHTool.PlaySound(collideBossSounds, base.transform.position);
			SendBossDamage(icollider.gameObject.GetComponent<BodyPart>());
			if (explosionPSOnBossPrefab[base.weaponLevelInInt] != null)
			{
				DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, icollider.transform.position);
			}
			hitCount = 0;
			if (!isOutdoors())
			{
				StartCoroutine(WaitAndMakeBossFlyForward());
			}
			else
			{
				StartCoroutine(WaitAndMakeBossFly());
			}
		}
		if (isSlashing && explosionCoolDownTimer <= 0f)
		{
			GameObject gameObject = icollider.gameObject;
			explosionCoolDownTimer = explosionCoolDown;
			if (gameObject.tag == "BodyPart" || !canOnlySlashBoss)
			{
				Vector3 velocity = icollider.rigidbody.velocity;
				velocity.x += velocity.x * 2f;
				if (velocity.y <= explosionForce)
				{
					velocity.y = explosionForce;
				}
				else
				{
					velocity.y += explosionForce;
				}
				if (!gameObject.rigidbody.isKinematic)
				{
					gameObject.rigidbody.velocity = velocity;
				}
				if (explosionPSOnBossPrefab[base.weaponLevelInInt] != null)
				{
					DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, icollider.transform.position);
				}
				if (gameObject.tag == "BodyPart")
				{
					hitCount++;
					GHTool.PlaySound(collideBossSounds, base.transform.position);
					SendBossDamage(gameObject.GetComponent<BodyPart>());
					if (gameObject.name == "body")
					{
						if (!gameObject.rigidbody.isKinematic)
						{
							gameObject.rigidbody.velocity = velocity * 2f;
						}
					}
					else
					{
						GameObject gameObject2 = PlayScene.instance.GetBoss().body.gameObject;
						if (!gameObject2.rigidbody.isKinematic)
						{
							gameObject2.rigidbody.velocity = velocity;
						}
					}
				}
			}
		}
		icollider.enabled = false;
		icollider.enabled = true;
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
		yield return new WaitForSeconds(1.8f);
		GHTool.RotateTo(bossScript.body.gameObject, Vector3.zero, 0.05f);
		GHTool.ScaleTo(bossScript.body.gameObject, Vector3.one, 0.05f);
		yield return new WaitForSeconds(0.05f);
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
