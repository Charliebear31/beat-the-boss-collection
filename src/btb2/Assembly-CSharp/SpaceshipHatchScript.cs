using System;
using System.Collections;
using UnityEngine;

public class SpaceshipHatchScript : MonoBehaviour
{
	public Collider bottomWall;

	public Collider leftWall;

	public Collider rightWall;

	public tk2dSprite hatchSprite;

	public tk2dSprite greenLight;

	public tk2dSprite redLight;

	public tk2dSprite glow;

	public AudioSource alarmAS;

	public AudioSource vaccumAS;

	public AudioClip hatchOpenSound;

	public ParticleSystem smokePS;

	protected bool hatchIsOpen;

	protected bool shouldSpawnNewBoss;

	protected int killCounts;

	protected int killsToOpenHatch = 5;

	protected BossScript currentBoss;

	protected void Start()
	{
		killsToOpenHatch = UnityEngine.Random.Range(3, 7);
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
		BossScript.bossWokeUpDelegate = (BossScript.BossWokeUpDelegate)Delegate.Combine(BossScript.bossWokeUpDelegate, new BossScript.BossWokeUpDelegate(bossWakeUpHandler));
		StageHandler.stageChangedDelegate = (StageHandler.StageChangedDelegate)Delegate.Combine(StageHandler.stageChangedDelegate, new StageHandler.StageChangedDelegate(stageChangedHandler));
	}

	protected void OnDestroy()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Remove(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
		StageHandler.stageChangedDelegate = (StageHandler.StageChangedDelegate)Delegate.Remove(StageHandler.stageChangedDelegate, new StageHandler.StageChangedDelegate(stageChangedHandler));
		BossScript.bossWokeUpDelegate = (BossScript.BossWokeUpDelegate)Delegate.Remove(BossScript.bossWokeUpDelegate, new BossScript.BossWokeUpDelegate(bossWakeUpHandler));
	}

	protected void bossDeathHandler(bool iIsDramaticKill, BossID iBossID, WeaponID iWeaponID, BodyPart iBodyPart)
	{
		killCounts++;
		if (killCounts >= killsToOpenHatch)
		{
			killCounts = 0;
			killsToOpenHatch = UnityEngine.Random.Range(3, 7);
			StartCoroutine(PrepareToOpenHatch());
		}
		else if (killCounts == killsToOpenHatch - 1 && greenLight != null)
		{
			GHTool.FadeTo(greenLight.gameObject, 1f, 1f);
		}
	}

	protected void stageChangedHandler(StageID iStageID)
	{
		if (currentBoss != null)
		{
			currentBoss.MakeBossKinematic(iIsKinematic: false);
		}
	}

	protected void bossWakeUpHandler(BossID iBossID)
	{
		if (currentBoss != null && currentBoss.bossID == iBossID && currentBoss.body.transform.position.y < PlayScene.instance.getStageFloorY())
		{
			currentBoss.MakeBossKinematic(iIsKinematic: false);
			shouldSpawnNewBoss = false;
			spawnNewBoss();
		}
	}

	private IEnumerator PrepareToOpenHatch()
	{
		yield return new WaitForSeconds(2f);
		if (GameModel.gameVolume == 1f && alarmAS != null)
		{
			alarmAS.Play();
		}
		if (greenLight != null)
		{
			for (int i = 0; i < 6; i++)
			{
				GHTool.FadeTo(greenLight.gameObject, 0f, 0.25f);
				yield return new WaitForSeconds(0.4f);
				GHTool.FadeTo(greenLight.gameObject, 1f, 0.25f);
				yield return new WaitForSeconds(0.4f);
			}
			greenLight.color = new Color(1f, 1f, 1f, 0f);
		}
		if (alarmAS != null)
		{
			alarmAS.Stop();
		}
		OpenHatch();
	}

	protected void OpenHatch()
	{
		hatchIsOpen = true;
		if (hatchOpenSound != null)
		{
			GHTool.PlaySound(hatchOpenSound, base.transform.position);
		}
		if (smokePS != null)
		{
			smokePS.enableEmission = true;
		}
		if (bottomWall != null)
		{
			bottomWall.isTrigger = true;
		}
		if (leftWall != null)
		{
			leftWall.isTrigger = false;
		}
		if (rightWall != null)
		{
			rightWall.isTrigger = false;
		}
		if (redLight != null)
		{
			redLight.color = Color.white;
		}
		if (GameModel.gameVolume == 1f && vaccumAS != null)
		{
			vaccumAS.Play();
		}
		if (hatchSprite != null)
		{
			hatchSprite.color = Color.white;
		}
		if (glow != null)
		{
			GHTool.FadeTo(glow.gameObject, 1f, 1f);
		}
		StartCoroutine(HatchOpened());
		StartCoroutine(autoCloseHatch());
	}

	protected void CloseHatch()
	{
		hatchIsOpen = false;
		if (hatchOpenSound != null)
		{
			GHTool.PlaySound(hatchOpenSound, base.transform.position);
		}
		if (smokePS != null)
		{
			smokePS.enableEmission = false;
		}
		if (bottomWall != null)
		{
			bottomWall.isTrigger = false;
		}
		if (leftWall != null)
		{
			leftWall.isTrigger = true;
		}
		if (rightWall != null)
		{
			rightWall.isTrigger = true;
		}
		if (redLight != null)
		{
			redLight.color = new Color(1f, 1f, 1f, 0f);
		}
		if (vaccumAS != null)
		{
			vaccumAS.Stop();
		}
		if (hatchSprite != null)
		{
			hatchSprite.color = Color.clear;
		}
		if (glow != null)
		{
			GHTool.FadeTo(glow.gameObject, 0f, 1f);
		}
	}

	private IEnumerator HatchOpened()
	{
		currentBoss = PlayScene.instance.GetBoss();
		while (hatchIsOpen)
		{
			if (currentBoss == null)
			{
				currentBoss = PlayScene.instance.GetBoss();
			}
			if (currentBoss == null)
			{
				break;
			}
			Vector3 forceDirection = (base.transform.position - currentBoss.head.transform.position).normalized * 100f;
			currentBoss.head.rigidbody.AddForce(forceDirection, ForceMode.Acceleration);
			yield return new WaitForSeconds(0.1f);
		}
	}

	private IEnumerator autoCloseHatch()
	{
		yield return new WaitForSeconds(10f);
		if (hatchIsOpen)
		{
			CloseHatch();
		}
	}

	protected void OnTriggerEnter(Collider iCollider)
	{
		if (hatchIsOpen && !(iCollider.tag != GHConst.TAG_BODY_PART) && iCollider.name.Contains("head"))
		{
			StartCoroutine("bossEnteredHatch");
		}
	}

	private IEnumerator bossEnteredHatch()
	{
		currentBoss = PlayScene.instance.GetCurrentBoss();
		if (currentBoss == null)
		{
			yield break;
		}
		shouldSpawnNewBoss = true;
		GHTool.MoveBy(currentBoss.head.gameObject, new Vector3(0f, -3f, 0f), 1f);
		yield return new WaitForSeconds(1f);
		if (currentBoss == null)
		{
			yield break;
		}
		GHTool.StopAnimation(currentBoss.head.gameObject);
		currentBoss.MoveBossTo(new Vector3(0f, PlayScene.instance.getStageFloorY() - 3f, currentBoss.transform.position.z));
		if (hatchIsOpen)
		{
			CloseHatch();
		}
		currentBoss.MakeBossKinematic(iIsKinematic: true);
		yield return new WaitForSeconds(1f);
		if (!(currentBoss == null))
		{
			currentBoss.MakeBossKinematic(iIsKinematic: false);
			if (shouldSpawnNewBoss && currentBoss != null && !currentBoss.IsBossDead())
			{
				spawnNewBoss();
			}
		}
	}

	protected void spawnNewBoss()
	{
		StartCoroutine(spawnNewBossEnum());
	}

	private IEnumerator spawnNewBossEnum()
	{
		if (!(currentBoss == null))
		{
			int index = (int)currentBoss.bossID;
			BossInfo info;
			do
			{
				index = (index + 1) % (GHConst.BOSS_ID_COUNT - 1);
				info = GameModel.instance.GetBossInfo((BossID)index);
			}
			while (info == null || info.bossPurchaseState != BossPurchaseState.Unlocked || info.bossID == BossID.BossEdit);
			BossScript newBoss = PlayScene.instance.SpawnBoss((BossID)index, PlayScene.instance.GetCurrentStage().defaultSpawnPos);
			currentBoss.transform.parent = base.transform;
			currentBoss.RescaleBoss(0.6f);
			currentBoss.SetBossExpressionWithText(BossExpression.Surprised, BossTextID.None, 1f);
			currentBoss.gameObject.AddComponent<SpaceshipEjectBossScript>();
			PlayScene.instance.RemoveBoss(currentBoss, destroyBoss: false);
			UnityEngine.Object.Destroy(currentBoss);
			currentBoss = newBoss;
		}
		yield break;
	}
}
