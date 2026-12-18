using System;
using UnityEngine;

public class PitchforkWeaponScript : SlashWeaponScript
{
	public int subType;

	private bool bossStabbed;

	private bool hasPlayerLetGo = true;

	private bool pitchforkSelected;

	private int numberOfStabs;

	private int stabThreshold = 5;

	private Vector3 stabOffset = Vector3.zero;

	public float[] wallHitCriticalChanceByLevel = new float[3] { 0.1f, 0.15f, 0.25f };

	public float wallHitDamageMultiplier = 4f;

	public float wallHitCoinMultiplier = 2f;

	public float wallHitMinimumVelocity = 0.035f;

	public float wallHitCriticalDamageMultiplier = 4f;

	public float wallHitCritcalCoinAmount = 5f;

	public GameObject wallHitEffect;

	private Vector3 previousBossHeadPosition = Vector3.zero;

	public GameObject bloodPrefab;

	private int bloodLevel;

	public int numberOfBloodLevels = 3;

	public string bloodStringName;

	protected override void Start()
	{
		base.Start();
		pitchforkSelected = true;
	}

	protected override void Update()
	{
		base.Update();
		if (!hasPlayerLetGo || pitchforkSelected)
		{
			GetComponent<AutoDestroyObject>().ResetDestroyTimer();
		}
		if (bossHead == null)
		{
			DestroyWeapon();
		}
		if (bossStabbed)
		{
			Vector3 zero = Vector3.zero;
			SphereCollider sphereCollider = (SphereCollider)GetComponent("SphereCollider");
			zero = base.transform.rotation * sphereCollider.center + sphereCollider.transform.position;
			if (zero.y - bossHead.transform.position.y > 5f)
			{
				MonoBehaviour.print("stabbed pitchfork release on collider boss head distance contingency, distance:" + (zero.y - bossHead.transform.position.y));
				explosionCoolDownTimer = 1f;
				dropBoss();
			}
		}
	}

	public bool isBossStabbed()
	{
		return bossStabbed;
	}

	public bool isHoldingPitchfork()
	{
		return !hasPlayerLetGo;
	}

	public bool isPitchforkSelected()
	{
		return pitchforkSelected;
	}

	private void startPitchforkControlBoss()
	{
		hasPlayerLetGo = false;
		bossHead.rigidbody.constraints = (RigidbodyConstraints)120;
		Vector3 zero = Vector3.zero;
		SphereCollider sphereCollider = (SphereCollider)GetComponent("SphereCollider");
		zero = base.transform.rotation * sphereCollider.center + sphereCollider.transform.position;
		GHDraggableObjectBossVersion component = bossHead.GetComponent<GHDraggableObjectBossVersion>();
		component.touchBegan(Camera.main.WorldToScreenPoint(zero));
	}

	private void movePitchforkControlBoss()
	{
		Vector3 zero = Vector3.zero;
		SphereCollider sphereCollider = (SphereCollider)GetComponent("SphereCollider");
		zero = base.transform.rotation * sphereCollider.center + sphereCollider.transform.position;
		GHDraggableObjectBossVersion component = bossHead.GetComponent<GHDraggableObjectBossVersion>();
		component.touchMoved(Camera.main.WorldToScreenPoint(zero));
	}

	private void endPitchforkControlBoss()
	{
		Vector3 position = bossHead.transform.position;
		hasPlayerLetGo = true;
		bossHead.rigidbody.constraints = (RigidbodyConstraints)56;
		Vector3 zero = Vector3.zero;
		SphereCollider sphereCollider = (SphereCollider)GetComponent("SphereCollider");
		zero = base.transform.rotation * sphereCollider.center + sphereCollider.transform.position;
		bossHead.transform.position = zero;
		GHDraggableObjectBossVersion component = bossHead.GetComponent<GHDraggableObjectBossVersion>();
		component.touchEnded(Camera.main.WorldToScreenPoint(bossHead.transform.position));
		base.transform.parent = bossHead.transform;
		bossHead.transform.position = position;
	}

	private void endPitchforkStab()
	{
		bossStabbed = false;
		base.transform.parent = null;
		numberOfStabs = 0;
	}

	private void dropBoss()
	{
		bossHead.rigidbody.constraints = (RigidbodyConstraints)56;
		GHDraggableObjectBossVersion component = bossHead.GetComponent<GHDraggableObjectBossVersion>();
		component.touchEnded(Camera.main.WorldToScreenPoint(bossHead.transform.position));
		endPitchforkStab();
	}

	public bool isClickOnFork(Vector3 iTouchPosition)
	{
		Vector3 worldPos = GameController.instance.ghTool.GetWorldPos(iTouchPosition);
		if ((worldPos - base.transform.position).magnitude < 1.4f)
		{
			MonoBehaviour.print("Pitchfork picked up");
			return true;
		}
		return false;
	}

	public override void WeaponAction(Vector3 iTouchEndedPosition, TouchType iTouchType)
	{
		if (bossStabbed && hasPlayerLetGo)
		{
			if (isClickOnFork(iTouchEndedPosition))
			{
				if (iTouchType == TouchType.OnBegan)
				{
					startPitchforkControlBoss();
					GameController.instance.ghTool.FadeTo(base.gameObject, 1f, 0.1f);
				}
			}
			else
			{
				endPitchforkStab();
			}
			base.transform.parent = null;
		}
		if (!bossStabbed)
		{
			switch (iTouchType)
			{
			case TouchType.OnBegan:
			{
				pitchforkSelected = true;
				GameController.instance.ghTool.FadeTo(base.gameObject, 1f, 0.1f);
				startSlashPosition = iTouchEndedPosition;
				lastDeltaPosition = iTouchEndedPosition;
				Vector3 worldPos = GameController.instance.ghTool.GetWorldPos(iTouchEndedPosition);
				worldPos.x += dragOffset.x;
				worldPos.y += dragOffset.y;
				worldPos.z = -0.48f;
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
				worldPos2.z = -0.48f;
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
				pitchforkSelected = false;
				isSlashing = false;
				lastDeltaPosition = Vector3.zero;
				hasPlayerLetGo = true;
				base.gameObject.transform.position = new Vector3(9999f, 9999f, 9999f);
				break;
			}
			rotateTowardsBoss();
			return;
		}
		movePitchforkControlBoss();
		switch (iTouchType)
		{
		case TouchType.OnBegan:
		{
			pitchforkSelected = true;
			GameController.instance.ghTool.FadeTo(base.gameObject, 1f, 0.1f);
			startSlashPosition = iTouchEndedPosition;
			lastDeltaPosition = iTouchEndedPosition;
			Vector3 worldPos3 = GameController.instance.ghTool.GetWorldPos(iTouchEndedPosition);
			worldPos3.x += dragOffset.x;
			worldPos3.y += dragOffset.y;
			worldPos3.z = -0.48f;
			if (slashingPS != null)
			{
				slashingPS.enableEmission = false;
			}
			base.gameObject.transform.position = worldPos3;
			lastDeltaPosition = worldPos3;
			GHUtility.PlaySound(creationSounds, worldPos3);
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
				float sqrMagnitude2 = (iTouchEndedPosition - startSlashPosition).sqrMagnitude;
				if (sqrMagnitude2 > MIN_SLASH_DISTANCE)
				{
					isSlashing = true;
				}
			}
			Vector3 worldPos4 = GameController.instance.ghTool.GetWorldPos(iTouchEndedPosition);
			worldPos4.x += dragOffset.x;
			worldPos4.y += dragOffset.y;
			worldPos4.z = -0.48f;
			base.gameObject.transform.position = Vector3.Lerp(base.gameObject.transform.position, worldPos4, 0.5f);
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
			MonoBehaviour.print("stabbed pitchfork released");
			pitchforkSelected = false;
			isSlashing = false;
			lastDeltaPosition = Vector3.zero;
			endPitchforkControlBoss();
			hasPlayerLetGo = true;
			break;
		}
	}

	protected override void OnTriggerEnter(Collider collider)
	{
		if (bossStabbed)
		{
			if (collider.gameObject.tag == "Wall" && !hasPlayerLetGo)
			{
				if (currentVelocity >= wallHitMinimumVelocity && bossHead.bossController.bossState != 0)
				{
					base.transform.position = bossHead.transform.position;
					isSlashing = false;
					lastDeltaPosition = Vector3.zero;
					dropBoss();
					Vector3 position = base.transform.position;
					if (wallHitCriticalChanceByLevel[currentLevel] >= Random.value)
					{
						MonoBehaviour.print("critical hit!");
						new MessageAttackBoss(bossHead, damage[currentLevel] * wallHitDamageMultiplier * wallHitCriticalDamageMultiplier, weaponType, WoundType.Bruise, coinsPerHit[currentLevel] * wallHitCoinMultiplier, criticalMultiplier);
						new MessageCreateCoins(wallHitCritcalCoinAmount, position);
					}
					else
					{
						new MessageAttackBoss(bossHead, damage[currentLevel] * wallHitDamageMultiplier, weaponType, WoundType.Bruise, coinsPerHit[currentLevel] * wallHitCoinMultiplier, criticalMultiplier);
					}
					GHUtility.PlaySound(collideWallSounds, base.transform.position);
					DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, bossHead.transform.position - (bossHead.transform.position - base.transform.position));
					if (destroyAnimationInFrontOfBoss)
					{
						position.z = -0.48f;
					}
					if (wallHitEffect != null)
					{
						GameObject gameObject = GameController.instance.InstantiatePS(wallHitEffect, position, Quaternion.identity);
					}
					explosionCoolDownTimer = 1f;
				}
				else
				{
					isSlashing = false;
					explosionCoolDownTimer = 1f;
					dropBoss();
				}
			}
		}
		else if (isSlashing && (explosionCount < maximumExplosionTimes || maximumExplosionTimes == -1) && explosionCoolDownTimer <= 0f)
		{
			GameObject gameObject2 = collider.gameObject;
			explosionCoolDownTimer = explosionCoolDown;
			if (gameObject2.tag == "BodyPart" || !canOnlySlashBoss)
			{
				Vector3 velocity = collider.rigidbody.velocity;
				if (velocity.y <= launchSpeed)
				{
					velocity.y = launchSpeed;
				}
				else
				{
					velocity.y += launchSpeed;
				}
				if (!gameObject2.rigidbody.isKinematic)
				{
					gameObject2.rigidbody.velocity = velocity;
				}
				Vector3 zero = Vector3.zero;
				SphereCollider sphereCollider = (SphereCollider)GetComponent("SphereCollider");
				zero = base.transform.rotation * sphereCollider.center + sphereCollider.transform.position;
				if (GetCurrentExplosionPrefab() != null)
				{
					DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, zero);
				}
				if (gameObject2.tag == "BodyPart")
				{
					GHUtility.PlaySound(collideBossSounds, base.transform.position);
					SendBossDamage(collider);
					if (gameObject2.name == "body")
					{
						if (!gameObject2.rigidbody.isKinematic)
						{
							gameObject2.rigidbody.velocity = velocity * 2f;
						}
					}
					else
					{
						GameObject gameObject3 = GameController.instance.currentBossRef.body.gameObject;
						gameObject3.rigidbody.velocity = velocity;
					}
					if (showBrightLight)
					{
						foregroundController.ShowBrightLight(0.8f, 0.001f, 0.01f, 0.001f);
					}
				}
				int num = (int)(Random.value * 100f);
				if (numberOfStabs <= 1)
				{
					AddBlood();
				}
				else if (numberOfStabs <= 3 && num < 50)
				{
					AddBlood();
				}
				else if (numberOfStabs <= 5 && num < 10)
				{
					AddBlood();
				}
				AddWallRemains(zero);
				numberOfStabs++;
				if (numberOfStabs > stabThreshold && !bossStabbed)
				{
					bossStabbed = true;
					AddBlood();
					AddBlood();
					startPitchforkControlBoss();
				}
			}
		}
		collider.enabled = false;
		collider.enabled = true;
	}

	protected void rotateTowardsBoss()
	{
		Vector3 forward = bossHead.transform.position - base.transform.position;
		if (forward.sqrMagnitude > 1f)
		{
			Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			base.transform.rotation = rotation;
			float f = (float)Math.PI / 180f * rotation.eulerAngles.z;
			float magnitude = dragOffset.magnitude;
			dragOffset.Set((0f - magnitude) * Mathf.Sin(f), magnitude * Mathf.Cos(f));
		}
	}

	protected virtual void AddBlood()
	{
		Transform transform = base.gameObject.transform.FindChild("Blood");
		GameObject gameObject;
		if (transform == null)
		{
			gameObject = UnityEngine.Object.Instantiate(bloodPrefab) as GameObject;
			gameObject.name = "Blood";
			gameObject.transform.parent = base.gameObject.transform;
			gameObject.transform.localPosition = Vector3.zero;
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localScale = new Vector3(1f, 1f, 1f);
			bloodLevel = 0;
		}
		else
		{
			gameObject = transform.gameObject;
			bloodLevel++;
		}
		tk2dSprite component = gameObject.GetComponent<tk2dSprite>();
		int num = 0;
		if (bloodLevel >= 3 && numberOfBloodLevels >= 3)
		{
			num = component.GetSpriteIdByName(bloodStringName + "3");
		}
		else if (bloodLevel == 2 && numberOfBloodLevels >= 2)
		{
			num = component.GetSpriteIdByName(bloodStringName + "2");
		}
		else if (bloodLevel <= 1 && numberOfBloodLevels >= 1)
		{
			num = component.GetSpriteIdByName(bloodStringName + "1");
		}
		if (num != 0)
		{
			component.spriteId = num;
		}
		AutoDestroyObject component2 = gameObject.GetComponent<AutoDestroyObject>();
		component2.ResetDestroyTimer();
	}

	public override void DragEndedOnMenuButton()
	{
		pitchforkSelected = false;
		GetComponent<AutoDestroyObject>().ResetDestroyTimer(3f);
	}
}
