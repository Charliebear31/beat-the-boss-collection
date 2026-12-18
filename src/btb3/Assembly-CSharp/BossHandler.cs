using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossHandler : MonoBehaviour
{
	public delegate void SpawnBossDelegate();

	private int custLevel;

	public GameObject talkBubblePrefab;

	public GameObject psDizzyPrefab;

	public GameObject psPukePrefab;

	public GameObject psSpawnPrefab;

	public GameObject psTearsPrefab;

	public GameObject bossBulletHolePrefab;

	public GameObject bossElectrifiedHeadPrefab;

	public GameObject bossElectrifiedBodyPrefab;

	public GameObject bossElectrifiedRightHandPrefab;

	public GameObject bossElectrifiedRightFootPrefab;

	public GameObject limbSeveredPS;

	public GameObject limbSeveredPSSmall;

	public GameObject limbSeveredPSLimb;

	public GameObject stoneBossPrefab;

	private BossScript currentBoss;

	private List<BossScript> allBosses = new List<BossScript>();

	private float currentHP;

	public static SpawnBossDelegate spawnBossDelegate;

	public BossCustomizationProfile bossCustomizationProfile { get; private set; }

	private void Update()
	{
	}

	public BossScript GetCurrentBoss()
	{
		if (GameModel.isTestMode && currentBoss == null)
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

	public GameObject GetBossPrefab()
	{
		return Resources.Load("Boss/Boss") as GameObject;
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
			Debug.LogWarning("Boss is NULL when trying to revive. Maybe he is just being recreated");
			return;
		}
		if (currentBoss.IsBossDead())
		{
			if (GameModel.instance.playerModel.playerInfo.GetRevives() > 0)
			{
				if (GameModel.isTestMode)
				{
					MonoBehaviour.print("GH: HUD reviving boss");
				}
				currentBoss.ReviveBoss();
				GameModel.instance.SpendHearts(1);
				ObjectiveModel.instance.AddToBossWakeUpObjectives();
			}
			else
			{
				currentBoss.SetBossExpressionWithText(BossExpression.Dead, BossTextID.NoMoreRevive, 0.3f);
			}
		}
		else
		{
			currentBoss.SetBossExpressionWithText(BossExpression.Surprised, BossTextID.NotDead, 0.3f);
		}
		HUD.instance.CloseMainMenu();
	}

	public void SetBossToDead()
	{
		currentBoss.SetToDead();
	}

	public BossScript SwitchBoss(Vector3 iSpawnPos)
	{
		float defaultMaxHP = GetDefaultMaxHP();
		if (currentBoss != null)
		{
			defaultMaxHP = currentBoss.currentHP;
		}
		BossScript iBossScript = currentBoss;
		BossScript result = SpawnBoss(iSpawnPos, iSetAsCurrentBoss: true, defaultMaxHP);
		RemoveBoss(iBossScript);
		return result;
	}

	public BossScript SpawnBoss(Vector3 iSpawnPos)
	{
		return SpawnBoss(iSpawnPos, iSetAsCurrentBoss: true, GetDefaultMaxHP());
	}

	public BossScript SpawnBoss(Vector3 iSpawnPos, bool iSetAsCurrentBoss, float iHP)
	{
		BossCustomizationProfile currentBossCustomizationProfile = GameModel.instance.bossModel.GetCurrentBossCustomizationProfile();
		if (bossCustomizationProfile != currentBossCustomizationProfile)
		{
			bossCustomizationProfile = currentBossCustomizationProfile;
		}
		GameObject bossPrefab = GetBossPrefab();
		BossScript bossScript;
		if (bossPrefab == null)
		{
			bossScript = SpawnBoss(Vector3.zero);
		}
		else
		{
			bossScript = Object.Instantiate(bossPrefab, new Vector3(iSpawnPos.x, iSpawnPos.y, -0.5f), Quaternion.identity).GetComponent<BossScript>();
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
				spawnBossDelegate();
			}
			bossScript.bubblePrefab = talkBubblePrefab;
			bossScript.psDizzyPrefab = psDizzyPrefab;
			bossScript.psPukePrefab = psPukePrefab;
			bossScript.psSpawnPrefab = psSpawnPrefab;
			bossScript.psTearsPrefab = psTearsPrefab;
			bossScript.bossBulletHolePrefab = bossBulletHolePrefab;
			bossScript.bossElectrifiedHeadPrefab = bossElectrifiedHeadPrefab;
			bossScript.bossElectrifiedBodyPrefab = bossElectrifiedBodyPrefab;
			bossScript.bossElectrifiedRightHandPrefab = bossElectrifiedRightHandPrefab;
			bossScript.bossElectrifiedRightFootPrefab = bossElectrifiedRightFootPrefab;
			bossScript.limbSeveredPS = limbSeveredPS;
			bossScript.limbSeveredPSSmall = limbSeveredPSSmall;
			bossScript.limbSeveredPSLimb = limbSeveredPSLimb;
			bossScript.stoneBossPrefab = stoneBossPrefab;
		}
		StartCoroutine(waitAndLoadCustomizations());
		return bossScript;
	}

	protected IEnumerator waitAndLoadCustomizations()
	{
		yield return null;
		LoadBossCustomizationProfile(bossCustomizationProfile);
	}

	public void ResetBosses(bool iIsRecoverHP)
	{
		if (currentBoss != null)
		{
			float defaultMaxHP = currentBoss.currentHP;
			if (iIsRecoverHP)
			{
				defaultMaxHP = GetDefaultMaxHP();
			}
			if (GameModel.isTestMode)
			{
				MonoBehaviour.print("Boss Current HP: " + defaultMaxHP);
			}
			if (!currentBoss.IsBossDead())
			{
				RemoveAllBosses();
				StartCoroutine(SpawnNewBossInStage(defaultMaxHP));
			}
			else
			{
				StartCoroutine(MoveBossInStage());
			}
		}
		else if (currentBoss == null)
		{
			RemoveAllBosses();
			StartCoroutine(SpawnNewBossInStage(GetDefaultMaxHP()));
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

	private IEnumerator SpawnNewBossInStage(float currentHP)
	{
		while (PlayScene.instance.IsStageLoading())
		{
			yield return new WaitForSeconds(0.2f);
		}
		if (GameModel.isTestMode)
		{
			MonoBehaviour.print("stage loaded ... spawning boss");
		}
		BossScript newBoss = SpawnBoss(PlayScene.instance.GetCurrentStage().defaultSpawnPos, iSetAsCurrentBoss: true, currentHP);
		if (this.currentHP < 0f)
		{
			newBoss.KillBossNoReward();
		}
		MakeBossNotKinematic();
	}

	private IEnumerator AddCrownToBossSoon(float iCrownCoins, float iCrownDiamonds)
	{
		yield return new WaitForSeconds(0.5f);
		GetCurrentBoss().AddCrownToBoss(iCrownCoins, iCrownDiamonds);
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
		if (iBossScript.pushCoinReward > 0f || iBossScript.pushDiamondReward > 0f)
		{
			StartCoroutine(AddCrownToBossSoon(iBossScript.pushCoinReward, iBossScript.pushDiamondReward));
		}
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

	public void LoadBossCustomizationProfile(BossCustomizationProfile bossCustomizationProfile)
	{
		currentBoss.head.SetBase(bossCustomizationProfile.bossBaseID);
		currentBoss.body.SetBase(bossCustomizationProfile.bossBaseID);
		currentBoss.leftFoot.SetBase(bossCustomizationProfile.bossBaseID);
		currentBoss.leftHand.SetBase(bossCustomizationProfile.bossBaseID);
		currentBoss.rightFoot.SetBase(bossCustomizationProfile.bossBaseID);
		currentBoss.rightHand.SetBase(bossCustomizationProfile.bossBaseID);
		currentBoss.head.SetBeardCustomization(bossCustomizationProfile.beardID);
		currentBoss.head.SetEyeBrowCustomization(bossCustomizationProfile.eyeID);
		currentBoss.head.SetEyeCustomization(bossCustomizationProfile.eyeID);
		currentBoss.head.SetHairCustomization(bossCustomizationProfile.hairID);
		currentBoss.head.SetMouthCustomization(bossCustomizationProfile.mouthID);
		currentBoss.head.SetNoseCustomization(bossCustomizationProfile.noseID);
		currentBoss.leftFoot.SetShoes(bossCustomizationProfile.shoeID);
		currentBoss.rightFoot.SetShoes(bossCustomizationProfile.shoeID);
		currentBoss.leftFoot.SetClothes(bossCustomizationProfile.clothingID);
		currentBoss.rightFoot.SetClothes(bossCustomizationProfile.clothingID);
		currentBoss.leftHand.SetClothes(bossCustomizationProfile.clothingID);
		currentBoss.rightHand.SetClothes(bossCustomizationProfile.clothingID);
		currentBoss.body.SetClothes(bossCustomizationProfile.clothingID);
		currentBoss.head.SetHatCustomization(bossCustomizationProfile.hatID);
		currentBoss.head.SetGlassesCustomization(bossCustomizationProfile.glassesID);
		currentBoss.SetBossVoice(bossCustomizationProfile.bossVoiceID);
	}

	public void SetBossBase(BossBaseID bossBaseID)
	{
		if (bossCustomizationProfile.bossBaseID != bossBaseID)
		{
			bossCustomizationProfile.bossBaseID = bossBaseID;
			currentBoss.head.SetBase(bossCustomizationProfile.bossBaseID);
			currentBoss.body.SetBase(bossCustomizationProfile.bossBaseID);
			currentBoss.leftFoot.SetBase(bossCustomizationProfile.bossBaseID);
			currentBoss.leftHand.SetBase(bossCustomizationProfile.bossBaseID);
			currentBoss.rightFoot.SetBase(bossCustomizationProfile.bossBaseID);
			currentBoss.rightHand.SetBase(bossCustomizationProfile.bossBaseID);
		}
	}

	public void SetBossShoes(ShoeID shoeID)
	{
		if (bossCustomizationProfile.shoeID != shoeID)
		{
			bossCustomizationProfile.shoeID = shoeID;
			currentBoss.leftFoot.SetShoes(bossCustomizationProfile.shoeID);
			currentBoss.rightFoot.SetShoes(bossCustomizationProfile.shoeID);
		}
	}

	public void SetBossClothing(ClothingID clothingID)
	{
		if (bossCustomizationProfile.clothingID != clothingID)
		{
			bossCustomizationProfile.clothingID = clothingID;
			currentBoss.leftFoot.SetClothes(bossCustomizationProfile.clothingID);
			currentBoss.rightFoot.SetClothes(bossCustomizationProfile.clothingID);
			currentBoss.leftHand.SetClothes(bossCustomizationProfile.clothingID);
			currentBoss.rightHand.SetClothes(bossCustomizationProfile.clothingID);
			currentBoss.body.SetClothes(bossCustomizationProfile.clothingID);
		}
	}

	public void SetBossBeard(BeardID beardID)
	{
		if (bossCustomizationProfile.beardID != beardID)
		{
			bossCustomizationProfile.beardID = beardID;
			currentBoss.head.SetBeardCustomization(beardID);
		}
	}

	public void SetBossEye(EyeID eyeID)
	{
		if (bossCustomizationProfile.eyeID != eyeID)
		{
			bossCustomizationProfile.eyeID = eyeID;
			currentBoss.head.SetEyeCustomization(eyeID);
			currentBoss.head.SetEyeBrowCustomization(eyeID);
		}
	}

	public void SetBossHair(HairID hairID)
	{
		if (bossCustomizationProfile.hairID != hairID)
		{
			bossCustomizationProfile.hairID = hairID;
			currentBoss.head.SetHairCustomization(hairID);
		}
	}

	public void SetBossMouth(MouthID mouthID)
	{
		if (bossCustomizationProfile.mouthID != mouthID)
		{
			bossCustomizationProfile.mouthID = mouthID;
			currentBoss.head.SetMouthCustomization(mouthID);
		}
	}

	public void SetBossNose(NoseID noseID)
	{
		if (bossCustomizationProfile.noseID != noseID)
		{
			bossCustomizationProfile.noseID = noseID;
			currentBoss.head.SetNoseCustomization(noseID);
		}
	}

	public void SetBossHat(HatID hatID)
	{
		if (bossCustomizationProfile.hatID != hatID)
		{
			bossCustomizationProfile.hatID = hatID;
			currentBoss.head.SetHatCustomization(hatID);
		}
	}

	public void SetBossGlasses(GlassesID glassesID)
	{
		if (bossCustomizationProfile.glassesID != glassesID)
		{
			bossCustomizationProfile.glassesID = glassesID;
			currentBoss.head.SetGlassesCustomization(glassesID);
		}
	}

	public void SetBossVoice(BossVoiceID bossVoiceID)
	{
		if (bossCustomizationProfile.bossVoiceID != bossVoiceID)
		{
			bossCustomizationProfile.bossVoiceID = bossVoiceID;
			currentBoss.SetBossVoice(bossVoiceID);
		}
	}
}
