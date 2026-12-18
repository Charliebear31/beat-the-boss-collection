using System.Collections;
using UnityEngine;

public class SqueakyHammerWeaponScript : SlashWeaponScript
{
	public float swingTime = 1f;

	public float[] swingAngleLevel = new float[2] { 75f, 80f };

	protected float swingTimer = -1f;

	protected bool swingingRight;

	public AudioClip swingSound;

	public int[] superSwingNumber = new int[2] { 10, 15 };

	public GameObject rightSqueaker;

	public GameObject leftSqueaker;

	public float squeakTime = 0.2f;

	public float swingHitForce = 3000f;

	public float superSwingHitForce = 6000f;

	public float megaSwingHitForce = 10000f;

	protected float swingAngle = 75f;

	protected int swingCount;

	protected bool superSwing;

	public bool megaSwing;

	public bool megaSwingRight;

	public float megaSwingTime = 1f;

	public float megaSwingAngle = 80f;

	public float megaSqueakTime = 0.2f;

	public float megaHitMultiplier = 5f;

	public Vector3 megaScale = new Vector3(3f, 3f, 1f);

	public AudioClip[] megaSwingSound;

	public AudioClip[] megaHitSound;

	public GameObject megaHitPS;

	protected bool alreadyHit;

	protected int consecutiveSuperHit;

	protected Vector3 initialScale;

	public float screenWidthOffset = 0.5f;

	public float specialHitChance = 0.02f;

	public int hitsToSpecial = 20;

	protected int hitCount;

	protected override void Start()
	{
		base.Start();
		superSwing = false;
		swingAngle = swingAngleLevel[base.weaponLevelInInt];
		alreadyHit = false;
		consecutiveSuperHit = 0;
		initialScale = theTransform.localScale;
	}

	protected override void Update()
	{
		if (explosionCoolDownTimer >= 0f)
		{
			explosionCoolDownTimer -= Time.deltaTime;
		}
		else if (hasCollided && !megaSwing)
		{
			hasCollided = false;
		}
		if (superSwing)
		{
			explosionCoolDownTimer = 0f;
			hasCollided = false;
			if (swingingRight)
			{
				swingTimer += Time.deltaTime;
				if (swingTimer >= swingTime * 2f)
				{
					if (megaSwing)
					{
						swingTimer = 0f;
					}
					else
					{
						swingTimer = swingTime;
						EndSuperSwing();
						if (GetExplosionPrefabOnWall() != null)
						{
							PlayScene.instance.InstantiateManagedGO(GetExplosionPrefabOnWall(), base.transform.position, base.transform.rotation);
						}
					}
				}
				float num = swingTimer / swingTime * 360f;
				base.transform.RotateAround(base.transform.position + base.transform.rotation * (Vector3.down * dragOffset.y), Vector3.forward, num - base.transform.rotation.eulerAngles.z);
				return;
			}
			swingTimer -= Time.deltaTime;
			if (swingTimer <= (0f - swingTime) * 2f)
			{
				if (megaSwing)
				{
					swingTimer = 0f;
				}
				else
				{
					swingTimer = 0f - swingTime;
					EndSuperSwing();
					if (GetExplosionPrefabOnWall() != null)
					{
						PlayScene.instance.InstantiateManagedGO(GetExplosionPrefabOnWall(), base.transform.position, base.transform.rotation);
					}
				}
			}
			float num2 = swingTimer / swingTime * 360f;
			base.transform.RotateAround(base.transform.position + base.transform.rotation * (Vector3.down * dragOffset.y), Vector3.forward, num2 - base.transform.rotation.eulerAngles.z);
		}
		else
		{
			if (megaSwing)
			{
				return;
			}
			if (swingingRight)
			{
				swingTimer += Time.deltaTime;
				if (swingTimer >= swingTime)
				{
					swingingRight = false;
					swingTimer = swingTime;
					if (GetExplosionPrefabOnWall() != null)
					{
						PlayScene.instance.InstantiateManagedGO(GetExplosionPrefabOnWall(), base.transform.position, base.transform.rotation);
					}
					swingCount++;
					if (swingCount >= superSwingNumber[base.weaponLevelInInt] && Random.value <= 0.02f)
					{
						Transform bossBodyTransform = PlayScene.instance.GetBossBodyTransform();
						if ((bossBodyTransform.position - base.gameObject.transform.position).normalized.x > 0f)
						{
							superSwing = true;
							swingTime *= 2f;
							InitializeSuperSwing();
							if (swingSound != null)
							{
								SoundManager.instance.PlaySound(swingSound, base.transform.position);
							}
						}
					}
				}
				float num3 = swingTimer / swingTime * swingAngle;
				base.transform.RotateAround(base.transform.position + base.transform.rotation * (Vector3.down * dragOffset.y), Vector3.forward, num3 - base.transform.rotation.eulerAngles.z);
				return;
			}
			swingTimer -= Time.deltaTime;
			if (swingTimer <= 0f - swingTime)
			{
				swingingRight = true;
				swingTimer = 0f - swingTime;
				if (GetExplosionPrefabOnWall() != null)
				{
					PlayScene.instance.InstantiateManagedGO(GetExplosionPrefabOnWall(), base.transform.position, base.transform.rotation);
				}
				if (swingCount >= superSwingNumber[base.weaponLevelInInt] && Random.value <= 0.2f)
				{
					Transform bossBodyTransform2 = PlayScene.instance.GetBossBodyTransform();
					if ((bossBodyTransform2.position - base.gameObject.transform.position).normalized.x < 0f)
					{
						superSwing = true;
						swingTime *= 2f;
						InitializeSuperSwing();
						if (swingSound != null)
						{
							SoundManager.instance.PlaySound(swingSound, base.transform.position);
						}
					}
				}
			}
			float num4 = swingTimer / swingTime * swingAngle;
			base.transform.RotateAround(base.transform.position + base.transform.rotation * (Vector3.down * dragOffset.y), Vector3.forward, num4 - base.transform.rotation.eulerAngles.z);
		}
	}

	protected void InitializeSuperSwing()
	{
		if (leftSqueaker != null)
		{
			TrailRenderer trailRenderer = (TrailRenderer)leftSqueaker.gameObject.GetComponent("TrailRenderer");
			if (trailRenderer != null)
			{
				trailRenderer.enabled = true;
			}
		}
	}

	protected void EndSuperSwing()
	{
		if (leftSqueaker != null)
		{
			TrailRenderer trailRenderer = (TrailRenderer)leftSqueaker.gameObject.GetComponent("TrailRenderer");
			if (trailRenderer != null)
			{
				trailRenderer.enabled = false;
			}
		}
		swingCount = 0;
		superSwing = false;
		swingTime /= 2f;
		if (!alreadyHit)
		{
			consecutiveSuperHit = 0;
		}
		alreadyHit = false;
	}

	public override void DoSlash(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos)
	{
		if (megaSwing)
		{
			return;
		}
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
		b.z = ((!weaponInFrontOfBoss) ? (-0.48f) : (-0.54f));
		Vector3 vector = new Vector3(dragOffset.x, dragOffset.y, 0f);
		b += base.transform.rotation * vector;
		base.gameObject.transform.position = Vector3.Lerp(base.gameObject.transform.position, b, 1f);
	}

	public virtual void SqueakerCollision(Collision iCollision, bool rightSqueaked)
	{
		if (iCollision == null)
		{
			return;
		}
		GameObject gameObject = null;
		if (!hasCollided)
		{
			explosionCoolDownTimer = explosionCoolDown;
			if (rightSqueaked)
			{
				if (rightSqueaker != null)
				{
					gameObject = rightSqueaker;
					if (megaSwing && !megaSwingRight)
					{
						return;
					}
				}
			}
			else
			{
				if (leftSqueaker != null)
				{
					gameObject = leftSqueaker;
				}
				if (megaSwing && megaSwingRight)
				{
					return;
				}
			}
		}
		if (!(gameObject != null))
		{
			return;
		}
		Squeak(gameObject);
		explosionCoolDownTimer = explosionCoolDown;
		if (hasCollided)
		{
			return;
		}
		GameObject gameObject2 = null;
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (megaSwing)
			{
				gameObject2 = megaHitPS;
				SoundManager.instance.PlaySound(megaHitSound, iCollision.transform.position);
				Debug.Log("MEgaHeit");
			}
			else
			{
				gameObject2 = GetExplosionPrefabOnBoss();
				SoundManager.instance.PlaySound(collideBossSounds, iCollision.transform.position);
			}
			SendBossDamage(iCollision);
			Transform bossBodyTransform = PlayScene.instance.GetBossBodyTransform();
			Vector3 zero = Vector3.zero;
			zero = ((!rightSqueaked) ? (bossBodyTransform.position - leftSqueaker.transform.position).normalized : (bossBodyTransform.position - rightSqueaker.transform.position).normalized);
			if (megaSwing)
			{
				PlayScene.instance.mainCameraScript.shakeCamera(0.115f, 0.05f);
				iCollision.gameObject.GetComponent<Rigidbody>().AddForce(zero * megaSwingHitForce);
			}
			else if (superSwing)
			{
				iCollision.gameObject.GetComponent<Rigidbody>().AddForce(zero * superSwingHitForce);
				if (!alreadyHit)
				{
					consecutiveSuperHit++;
					alreadyHit = true;
					checkObjective();
				}
			}
			else
			{
				iCollision.gameObject.GetComponent<Rigidbody>().AddForce(zero * swingHitForce);
			}
			hasCollided = true;
		}
		else if (iCollision.gameObject.tag == GHConst.TAG_WALL || doWallExplosionOnOthers)
		{
			gameObject2 = GetExplosionPrefabOnWall();
			SoundManager.instance.PlaySound(collideWallSounds, iCollision.transform.position);
		}
		else
		{
			gameObject2 = GetExplosionPrefabOnWall();
			SoundManager.instance.PlaySound(collideWallSounds, iCollision.transform.position);
		}
		DoExplosion(gameObject2, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, gameObject.transform.position);
		if (remainPrefabs.Length > 0)
		{
			CreateRemains(iCollision.gameObject, iCollision.transform.position, remainPrefabs[0]);
		}
		if (!megaSwing)
		{
			hasCollided = true;
		}
	}

	protected virtual void Squeak(GameObject squeaker)
	{
		if (squeaker != null)
		{
			if (megaSwing)
			{
				GHTool.ScaleTo(squeaker, new Vector3(0.2f, 1f, 1f), megaSqueakTime);
			}
			else
			{
				GHTool.ScaleTo(squeaker, new Vector3(0.2f, 1f, 1f), squeakTime);
			}
			StartCoroutine("Unsqueak", squeaker);
		}
	}

	protected virtual IEnumerator Unsqueak(GameObject squeaker)
	{
		if (squeaker != null)
		{
			if (megaSwing)
			{
				yield return new WaitForSeconds(megaSqueakTime);
				GHTool.ScaleTo(squeaker, new Vector3(1f, 1f, 1f), megaSqueakTime);
			}
			else
			{
				yield return new WaitForSeconds(squeakTime);
				GHTool.ScaleTo(squeaker, new Vector3(1f, 1f, 1f), squeakTime);
			}
		}
	}

	protected virtual void checkObjective()
	{
		if (consecutiveSuperHit >= 3)
		{
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia25, 1);
			consecutiveSuperHit = 0;
			StartCoroutine(ActivateMegaSwing());
		}
		else
		{
			Debug.Log("hitcount:" + consecutiveSuperHit);
		}
	}

	protected virtual IEnumerator ActivateMegaSwing()
	{
		BossScript boss = PlayScene.instance.GetBoss();
		if (!superSwing || !(boss != null))
		{
			yield break;
		}
		EndSuperSwing();
		megaSwing = true;
		base.gameObject.transform.localScale = megaScale;
		Vector3 bossPosition = boss.head.transform.position;
		float screenHeight = PlayScene.instance.mainCamera.orthographicSize;
		float screenWidth = screenHeight * PlayScene.instance.mainCamera.aspect;
		SoundManager.instance.PlaySound(megaSwingSound, base.transform.position);
		hasCollided = true;
		for (int i = 0; i < 3; i++)
		{
			if (i > 0)
			{
				yield return new WaitForSeconds(megaSwingTime);
			}
			if (bossPosition.x > 0f)
			{
				megaSwingRight = true;
				GHTool.MoveTo(base.gameObject, new Vector3(0f - screenWidth + screenWidthOffset, 0f, theTransform.position.z), megaSwingTime);
				GHTool.RotateTo(base.gameObject, Quaternion.identity.eulerAngles, megaSwingTime);
				yield return new WaitForSeconds(megaSwingTime);
				explosionCoolDownTimer = 0f;
				hasCollided = false;
				SoundManager.instance.PlaySound(megaSwingSound, base.transform.position);
				bossPosition = boss.head.transform.position;
				Vector3 hitPosition = bossPosition - rightSqueaker.transform.localPosition;
				hitPosition.z = theTransform.position.z;
				GHTool.MoveTo(base.gameObject, hitPosition, megaSwingTime);
				GHTool.RotateBy(base.gameObject, new Vector3(0f, 0f, 0f - megaSwingAngle), megaSwingTime);
			}
			else
			{
				megaSwingRight = false;
				GHTool.MoveTo(base.gameObject, new Vector3(screenWidth - screenWidthOffset, 0f, theTransform.position.z), megaSwingTime);
				GHTool.RotateTo(base.gameObject, Quaternion.identity.eulerAngles, megaSwingTime);
				yield return new WaitForSeconds(megaSwingTime);
				explosionCoolDownTimer = 0f;
				hasCollided = false;
				SoundManager.instance.PlaySound(megaSwingSound, base.transform.position);
				bossPosition = boss.head.transform.position;
				Vector3 hitPosition2 = bossPosition - leftSqueaker.transform.localPosition;
				hitPosition2.z = theTransform.position.z;
				GHTool.MoveTo(base.gameObject, bossPosition, megaSwingTime);
				GHTool.RotateBy(base.gameObject, new Vector3(0f, 0f, megaSwingAngle), megaSwingTime);
			}
		}
		StartCoroutine(EndMegaSwing());
	}

	protected virtual IEnumerator EndMegaSwing()
	{
		yield return new WaitForSeconds(megaSwingTime + 0.2f);
		megaSwing = false;
		base.gameObject.transform.localScale = initialScale;
		base.gameObject.transform.position = GHConst.POS_OFF_SCREEN;
	}
}
