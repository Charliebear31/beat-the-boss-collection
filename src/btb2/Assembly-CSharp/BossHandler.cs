using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossHandler : MonoBehaviour
{
	public delegate void SpawnBossDelegate(BossID iBossID);

	public GameObject bossJoePrefab;

	public GameObject bossJackPrefab;

	public GameObject talkBubblePrefab;

	public GameObject psDizzyPrefab;

	public GameObject psPukePrefab;

	public GameObject psSpawnPrefab;

	public GameObject psFatFoodExplodePrefab;

	public GameObject psExplodePrefab;

	public GameObject bossGutsPrefab;

	public GameObject psTearsPrefab;

	public GameObject bossZitPrefab;

	public GameObject bossBulletHolePrefab;

	public GameObject bossElectrifiedHeadPrefab;

	public GameObject bossElectrifiedBodyPrefab;

	public GameObject bossElectrifiedRightHandPrefab;

	public GameObject bossElectrifiedRightFootPrefab;

	public GameObject limbSeveredPS;

	public GameObject limbSeveredPSSmall;

	public GameObject limbSeveredPSLimb;

	public AudioClip fruitNinjaExplosion;

	public GameObject iceBlockPrefab;

	private BossScript currentBoss;

	private List<BossScript> allBosses = new List<BossScript>();

	private float currentHP;

	public static SpawnBossDelegate spawnBossDelegate;

	public BossScript GetCurrentBoss()
	{
		if (currentBoss == null)
		{
			MonoBehaviour.print("GET CURRENT BOSS = NULL");
		}
		return currentBoss;
	}

	public BossScript GetBoss()
	{
		return currentBoss;
	}

	public float GetDefaultMaxHP()
	{
		return GameModel.instance.serverVars.boosDefaultHP;
	}

	public void RememberBossHP()
	{
		if (currentBoss == null)
		{
			Debug.LogWarning("BossScript is NULL!");
			return;
		}
		currentHP = currentBoss.currentHP;
		if (currentBoss.IsBossDead())
		{
			currentHP = -10000f;
		}
	}

	public GameObject GetBossPrefab(BossID iBossID)
	{
		return Resources.Load("Boss/" + iBossID) as GameObject;
	}

	public void MakeBossKinematic()
	{
		GetCurrentBoss().MakeBossKinematic(iIsKinematic: true);
	}

	public void MakeBossNotKinematic()
	{
		GetCurrentBoss().MakeBossKinematic(iIsKinematic: false);
	}

	public void ReviveBoss()
	{
		if (currentBoss == null)
		{
			Debug.LogWarning("BossScript is NULL!");
		}
		else
		{
			currentBoss.ReviveBoss();
		}
	}

	public BossScript SwitchBoss(BossID iBossID, Vector3 iSpawnPos)
	{
		float defaultMaxHP = GetDefaultMaxHP();
		if (currentBoss != null)
		{
			defaultMaxHP = currentBoss.currentHP;
		}
		BossScript iBossScript = currentBoss;
		BossScript result = SpawnBoss(iBossID, iSpawnPos, iSetAsCurrentBoss: true, defaultMaxHP);
		RemoveBoss(iBossScript);
		return result;
	}

	public BossScript SpawnBoss(BossID iBossID, Vector3 iSpawnPos)
	{
		return SpawnBoss(iBossID, iSpawnPos, iSetAsCurrentBoss: true, GetDefaultMaxHP());
	}

	public BossScript SpawnBoss(BossID iBossID, Vector3 iSpawnPos, bool iSetAsCurrentBoss, float iHP)
	{
		MonoBehaviour.print("@bossid:" + iBossID);
		GameObject bossPrefab = GetBossPrefab(iBossID);
		BossScript bossScript;
		if (bossPrefab == null)
		{
			Debug.LogError(string.Concat("Cannot find boss prefab for Boss ", iBossID, ".\nSo we will spawn JOE Teacher as default!"));
			bossScript = SpawnBoss(BossID.BossJoeTeacher, Vector3.zero);
		}
		else
		{
			bossScript = (Object.Instantiate(bossPrefab, new Vector3(iSpawnPos.x, iSpawnPos.y, -0.5f), Quaternion.identity) as GameObject).GetComponent<BossScript>();
			if (bossScript == null)
			{
				MonoBehaviour.print("resultBossScript = NULL");
			}
			bossScript.InitScriptWithHP(iHP);
			if (iSetAsCurrentBoss || currentBoss == null)
			{
				currentBoss = bossScript;
			}
			AddBoss(bossScript);
			if (spawnBossDelegate != null)
			{
				spawnBossDelegate(GetCurrentBoss().bossID);
			}
			bossScript.bubblePrefab = talkBubblePrefab;
			bossScript.psDizzyPrefab = psDizzyPrefab;
			bossScript.psPukePrefab = psPukePrefab;
			bossScript.psSpawnPrefab = psSpawnPrefab;
			bossScript.psFatFoodExplodePrefab = psFatFoodExplodePrefab;
			bossScript.psExplodePrefab = psExplodePrefab;
			bossScript.bossGutsPrefab = bossGutsPrefab;
			bossScript.psTearsPrefab = psTearsPrefab;
			bossScript.bossZitPrefab = bossZitPrefab;
			bossScript.bossBulletHolePrefab = bossBulletHolePrefab;
			bossScript.bossElectrifiedHeadPrefab = bossElectrifiedHeadPrefab;
			bossScript.bossElectrifiedBodyPrefab = bossElectrifiedBodyPrefab;
			bossScript.bossElectrifiedRightHandPrefab = bossElectrifiedRightHandPrefab;
			bossScript.bossElectrifiedRightFootPrefab = bossElectrifiedRightFootPrefab;
			bossScript.limbSeveredPS = limbSeveredPS;
			bossScript.limbSeveredPSSmall = limbSeveredPSSmall;
			bossScript.limbSeveredPSLimb = limbSeveredPSLimb;
			bossScript.fruitNinjaExplosion = fruitNinjaExplosion;
			bossScript.iceBlockPrefab = iceBlockPrefab;
		}
		if (bossScript.bossID != iBossID)
		{
			Debug.LogError("Boss ID is WRONG for:" + iBossID);
		}
		return bossScript;
	}

	public void ResetBosses(bool iIsRecoverHP)
	{
		if (currentBoss != null)
		{
			BossID bossID = currentBoss.bossID;
			MonoBehaviour.print("tempCurrentBossID:" + bossID);
			float defaultMaxHP = currentBoss.currentHP;
			if (iIsRecoverHP)
			{
				defaultMaxHP = GetDefaultMaxHP();
			}
			MonoBehaviour.print("Boss Current HP: " + defaultMaxHP);
			if (!currentBoss.IsBossDead())
			{
				RemoveAllBosses();
				StartCoroutine(SpawnNewBossInStage(bossID, defaultMaxHP));
			}
			else
			{
				StartCoroutine(MoveBossInStage());
			}
		}
		else if (currentBoss == null)
		{
			RemoveAllBosses();
			StartCoroutine(SpawnNewBossInStage(GameModel.instance.playerInfo.lastSelectedBoss, GetDefaultMaxHP()));
		}
	}

	private IEnumerator MoveBossInStage()
	{
		while (PlayScene.instance.IsStageLoading())
		{
			yield return new WaitForSeconds(0.2f);
		}
		MonoBehaviour.print("stage loaded ... moving boss");
		MoveBossTo(currentBoss, PlayScene.instance.GetCurrentStage().defaultSpawnPos);
		MakeBossNotKinematic();
	}

	private IEnumerator SpawnNewBossInStage(BossID currentBossID, float currentHP)
	{
		while (PlayScene.instance.IsStageLoading())
		{
			yield return new WaitForSeconds(0.2f);
		}
		MonoBehaviour.print("stage loaded ... spawning boss");
		BossScript newBoss = SpawnBoss(currentBossID, PlayScene.instance.GetCurrentStage().defaultSpawnPos, iSetAsCurrentBoss: true, currentHP);
		if (this.currentHP < 0f)
		{
			newBoss.KillBoss();
		}
		MakeBossNotKinematic();
	}

	public void MoveBossTo(BossScript iBossScript, Vector3 iPos)
	{
		iBossScript.head.transform.position = new Vector3(iPos.x, iPos.y, iBossScript.head.transform.position.z);
		iBossScript.body.transform.position = new Vector3(iPos.x, iPos.y, iBossScript.body.transform.position.z);
		iBossScript.leftFoot.transform.position = new Vector3(iPos.x, iPos.y, iBossScript.leftFoot.transform.position.z);
		iBossScript.leftHand.transform.position = new Vector3(iPos.x, iPos.y, iBossScript.leftHand.transform.position.z);
		iBossScript.rightFoot.transform.position = new Vector3(iPos.x, iPos.y, iBossScript.rightFoot.transform.position.z);
		iBossScript.rightHand.transform.position = new Vector3(iPos.x, iPos.y, iBossScript.rightHand.transform.position.z);
	}

	public void AddBoss(BossScript iBossScript)
	{
		allBosses.Add(iBossScript);
	}

	public void RemoveBoss(BossScript iBossScript)
	{
		RemoveBoss(iBossScript, destroyBoss: true);
	}

	public void RemoveBoss(BossScript iBossScript, bool destroyBoss)
	{
		allBosses.Remove(iBossScript);
		if (destroyBoss && iBossScript != null)
		{
			iBossScript.DestroyBoss();
		}
	}

	public void RemoveAllBosses()
	{
		for (int num = allBosses.Count - 1; num >= 0; num--)
		{
			RemoveBoss(allBosses[num]);
		}
	}
}
