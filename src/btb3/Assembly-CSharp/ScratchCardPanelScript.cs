using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ScratchCardPanelScript : MonoBehaviour
{
	public delegate void ScratchCardFinishedCallback(ScratchCardPanelScript iScratchCard);

	public ScratcherScript[] scratchPads = new ScratcherScript[9];

	public ScratchPrizeRowScript[] prizeRows = new ScratchPrizeRowScript[6];

	public SpriteText serialNumber;

	public tk2dSprite grandPrizeSprite;

	public tk2dSprite secondPrizeSprite;

	public GHSpriteText grandPrizeAmountText;

	public GHSpriteText secondPrizeAmountText;

	public tk2dSprite grandPrizeHighlight;

	public tk2dSprite secondPrizeHighlight;

	public tk2dSprite stickerSprite;

	public GameObject highlightPS;

	public GameObject rewardPS;

	public GameObject rewardAnimationEndPoint;

	public GameObject burstPS;

	public GameObject lameBurstPS;

	public AudioClip fireworkSound;

	public tk2dSprite BG1;

	public tk2dSprite BG2;

	private Color[] BG1Colors = new Color[8]
	{
		new Color(26f / 85f, 0.36862746f, 41f / 85f),
		new Color(28f / 51f, 78f / 85f, 0.5137255f),
		new Color(2f / 15f, 0.4117647f, 0.57254905f),
		new Color(0.08627451f, 8f / 51f, 38f / 51f),
		new Color(8f / 15f, 0.02745098f, 0.21960784f),
		new Color(0.29411766f, 13f / 85f, 0.6156863f),
		new Color(0.47058824f, 0.61960787f, 0.20392157f),
		new Color(29f / 85f, 0.9372549f, 13f / 15f)
	};

	private Color[] BG2Colors = new Color[8]
	{
		new Color(0.6745098f, 0.78039217f, 0.45490196f),
		new Color(25f / 51f, 0.80784315f, 18f / 85f),
		new Color(0.20392157f, 0.654902f, 0.654902f),
		new Color(0.6784314f, 0.58431375f, 0.4f),
		new Color(0.5019608f, 0.6313726f, 24f / 85f),
		new Color(84f / 85f, 3f / 85f, 21f / 85f),
		new Color(8f / 15f, 0.5019608f, 0.38431373f),
		new Color(0.49803922f, 0.96862745f, 72f / 85f)
	};

	private int maxScratchesAllowed;

	private ScratcherScript currentScratcher;

	private ArrayList beingScratched = new ArrayList();

	private ArrayList notYetScratchedList = new ArrayList();

	private Dictionary<ScratcherScript, int> scratchPadReward = new Dictionary<ScratcherScript, int>();

	public ScratchCardFinishedCallback scratchCardFinishedCallback;

	private float rotateDuration = 1.3f;

	private float ratateFreq = 1f;

	private Reward[] allRewards = new Reward[6];

	private Reward[] allScratchSlots = new Reward[9];

	public static float[] DEFAULT_SLOT_VALUES = new float[9] { 200f, 80f, 50f, 50f, 30f, 10f, 10f, 45f, 25f };

	private float[] scratchSlotWeightsArray = new float[9];

	public int currentScratchNum { get; private set; }

	public int fullyScratchedPads { get; private set; }

	public bool scratchingCard { get; private set; }

	public bool isHighChanceCard { get; private set; }

	public bool isScratchingOnePad { get; private set; }

	private void Start()
	{
		isScratchingOnePad = false;
		ScratcherScript[] array = scratchPads;
		foreach (ScratcherScript scratcherScript in array)
		{
			if (scratcherScript != null)
			{
				scratcherScript.canIScratch = (ScratcherScript.CanIScratch)Delegate.Combine(scratcherScript.canIScratch, new ScratcherScript.CanIScratch(CanPadScratch));
				scratcherScript.fullyScratchedCallback = (ScratcherScript.FullyScratchedCallback)Delegate.Combine(scratcherScript.fullyScratchedCallback, new ScratcherScript.FullyScratchedCallback(FullyScratchedPad));
				scratcherScript.firstScratchCallback = (ScratcherScript.FirstScratchCallback)Delegate.Combine(scratcherScript.firstScratchCallback, new ScratcherScript.FirstScratchCallback(FirstScratchCallback));
			}
		}
		ScratchPrizeRowScript[] array2 = prizeRows;
		foreach (ScratchPrizeRowScript scratchPrizeRowScript in array2)
		{
			if (scratchPrizeRowScript != null)
			{
				scratchPrizeRowScript.ClearHighlights();
				scratchPrizeRowScript.rewardForPrizeCallback = (ScratchPrizeRowScript.RewardForPrize)Delegate.Combine(scratchPrizeRowScript.rewardForPrizeCallback, new ScratchPrizeRowScript.RewardForPrize(RewardUser));
			}
		}
		prizeRows[1].SetMaxHighlightCount(2);
		prizeRows[2].SetMaxHighlightCount(1);
		prizeRows[3].SetMaxHighlightCount(1);
		prizeRows[4].SetMaxHighlightCount(1);
		prizeRows[5].SetMaxHighlightCount(1);
		prizeRows[2].SetPrizeAmount(100);
		prizeRows[3].SetPrizeAmount(100);
		prizeRows[4].SetPrizeAmount(100);
		prizeRows[5].SetPrizeAmount(100);
		ShowHighlight(iShow: false);
		ShowRewardPS(iShow: false);
		StartCoroutine(DoTestScratchCardSoon());
		ratateFreq = 370f / rotateDuration;
	}

	private IEnumerator DoTestScratchCardSoon()
	{
		yield return new WaitForSeconds(0.1f);
		SetupCard();
	}

	private void Update()
	{
		highlightPS.transform.Rotate(new Vector3(0f, 0f, ratateFreq * Time.deltaTime));
	}

	public void SetupCard()
	{
		scratchingCard = false;
		scratchPadReward.Clear();
		maxScratchesAllowed = 0;
		currentScratchNum = 0;
		fullyScratchedPads = 0;
		beingScratched.Clear();
		notYetScratchedList.Clear();
		ScratcherScript[] array = scratchPads;
		foreach (ScratcherScript scratcherScript in array)
		{
			if (scratcherScript != null)
			{
				scratcherScript.ResetScratch();
				notYetScratchedList.Add(scratcherScript);
			}
		}
		ScratchPrizeRowScript[] array2 = prizeRows;
		foreach (ScratchPrizeRowScript scratchPrizeRowScript in array2)
		{
			if (scratchPrizeRowScript != null)
			{
				scratchPrizeRowScript.ClearHighlights();
			}
		}
		GetNextRandomCard();
		GHTool.FadeTo(stickerSprite.gameObject, 1f, 0.01f);
		int num = UnityEngine.Random.Range(0, BG1Colors.Length);
		BG1.color = BG1Colors[num];
		BG2.color = BG2Colors[num];
		prizeRows[0].SetPrizeSprites("inventoryGrandPrize");
		prizeRows[1].SetPrizeSprites("inventorySecondPrize");
		grandPrizeSprite.SetSprite("inventory" + ((allRewards[0].GetRewardID() != RewardID.WeaponPart) ? allRewards[0].GetRewardID().ToString() : allRewards[0].GetWeaponPartID().ToString()));
		secondPrizeSprite.SetSprite("inventory" + ((allRewards[1].GetRewardID() != RewardID.WeaponPart) ? allRewards[1].GetRewardID().ToString() : allRewards[1].GetWeaponPartID().ToString()));
		grandPrizeHighlight.gameObject.SetActive(value: false);
		secondPrizeHighlight.gameObject.SetActive(value: false);
		if (allRewards[0].GetRewardID() == RewardID.WeaponPart || allRewards[0].GetRewardCount() == 1)
		{
			grandPrizeAmountText.gameObject.SetActive(value: false);
		}
		else
		{
			grandPrizeAmountText.Text = string.Empty + allRewards[0].GetRewardCount();
			grandPrizeAmountText.gameObject.SetActive(value: true);
		}
		if (allRewards[1].GetRewardID() == RewardID.WeaponPart || allRewards[1].GetRewardCount() == 1)
		{
			secondPrizeAmountText.gameObject.SetActive(value: false);
		}
		else
		{
			secondPrizeAmountText.Text = string.Empty + allRewards[1].GetRewardCount();
			secondPrizeAmountText.gameObject.SetActive(value: true);
		}
		for (int k = 2; k < allRewards.Length; k++)
		{
			Reward reward = allRewards[k];
			if (reward.GetRewardID() == RewardID.WeaponPart)
			{
				string text = reward.GetWeaponPartID().ToString();
				prizeRows[k].SetPrizeSprites("inventory" + text);
				prizeRows[k].SetPrizeAmount(1);
			}
			else
			{
				string text2 = reward.GetRewardID().ToString();
				prizeRows[k].SetPrizeSprites("inventory" + text2);
				prizeRows[k].SetPrizeAmount(reward.GetRewardCount());
			}
		}
		long num2 = UnityEngine.Random.Range(1000, 10000);
		long num3 = UnityEngine.Random.Range(100, 1000);
		long num4 = UnityEngine.Random.Range(10, 100);
		long num5 = UnityEngine.Random.Range(1000, 10000);
		serialNumber.Text = "#" + num2 + "-" + num3 + "-" + num4 + "-" + num5;
	}

	public int GetScratchedCount()
	{
		return beingScratched.Count;
	}

	private void MoveHighlightToPad(int iPadNum)
	{
		if (iPadNum >= 0 && iPadNum < scratchPads.Length)
		{
			highlightPS.transform.position = scratchPads[iPadNum].transform.position;
			highlightPS.transform.parent = base.gameObject.transform;
		}
	}

	private void MoveHighlightToPad(ScratcherScript iScratcherScript)
	{
		if (!(iScratcherScript == null))
		{
			highlightPS.transform.position = iScratcherScript.transform.position;
			highlightPS.transform.parent = iScratcherScript.gameObject.transform;
		}
	}

	private IEnumerator ShowHighlightOnce(ScratcherScript iScratcherScript)
	{
		if (iScratcherScript != null)
		{
			MoveHighlightToPad(iScratcherScript);
			ShowHighlight(iShow: true);
			yield return new WaitForSeconds(rotateDuration + 0.1f);
			ShowHighlight(iShow: false);
		}
	}

	private void ShowHighlight(bool iShow)
	{
		ParticleSystem componentInChildren = highlightPS.GetComponentInChildren<ParticleSystem>();
		if (componentInChildren != null)
		{
			componentInChildren.enableEmission = iShow;
		}
	}

	private void ShowRewardPS(bool iShow)
	{
		ParticleSystem componentInChildren = rewardPS.GetComponentInChildren<ParticleSystem>();
		if (componentInChildren != null)
		{
			componentInChildren.enableEmission = iShow;
		}
	}

	public bool AddScratch()
	{
		isScratchingOnePad = false;
		maxScratchesAllowed++;
		return maxScratchesAllowed < 9;
	}

	public int GetFreeScratchesLeft()
	{
		return maxScratchesAllowed - currentScratchNum;
	}

	public void StartScratching()
	{
		isScratchingOnePad = false;
		scratchingCard = true;
		maxScratchesAllowed = 1;
		GHTool.FadeTo(stickerSprite.gameObject, 0f, 0.5f);
	}

	private bool CanPadScratch(ScratcherScript iScratchScript)
	{
		if (!scratchingCard)
		{
			return false;
		}
		if (beingScratched.Contains(iScratchScript))
		{
			return true;
		}
		if (currentScratchNum < maxScratchesAllowed)
		{
			beingScratched.Add(iScratchScript);
			notYetScratchedList.Remove(iScratchScript);
			currentScratchNum++;
			return true;
		}
		return false;
	}

	private void FullyScratchedPad(ScratcherScript iScratchScript)
	{
		isScratchingOnePad = false;
		ShowHighlight(iShow: false);
		SoundManager.instance.PlaySound(SoundEnum.soundGetItem);
		StartCoroutine(ShowHighlightOnce(iScratchScript));
		fullyScratchedPads++;
		int num = scratchPadReward[iScratchScript];
		int num2 = num;
		if (num2 >= 8)
		{
			num2 = 1;
		}
		else if (num2 >= 6)
		{
			num2 = 0;
		}
		prizeRows[num2].ShowNextHighlight();
		if (fullyScratchedPads >= maxScratchesAllowed)
		{
			scratchCardFinishedCallback(this);
		}
		if (num2 == 0 && prizeRows[num2].Highlights >= 3)
		{
			StartCoroutine("GrandPrizeFireworks");
		}
		else if (num2 == 1 && prizeRows[num2].Highlights >= 2)
		{
			HUD.instance.narrator.PlayMessage(NarratorMessageID.NotificationSecondPrizeScratchCard);
			GameObject gameObject = UnityEngine.Object.Instantiate(burstPS, new Vector3(iScratchScript.gameObject.transform.position.x, iScratchScript.gameObject.transform.position.y, iScratchScript.gameObject.transform.position.z - 0.02f), Quaternion.identity);
			gameObject.layer = 8;
			if (fireworkSound != null)
			{
				SoundManager.instance.PlaySound(fireworkSound);
			}
		}
		else
		{
			GameObject gameObject2 = UnityEngine.Object.Instantiate(lameBurstPS, new Vector3(iScratchScript.gameObject.transform.position.x, iScratchScript.gameObject.transform.position.y, iScratchScript.gameObject.transform.position.z - 0.02f), Quaternion.identity);
			gameObject2.layer = 8;
		}
		ShowHighlight(iShow: false);
	}

	private IEnumerator GrandPrizeFireworks()
	{
		HUD.instance.narrator.PlayMessage(NarratorMessageID.NotificationGrandPrizeScratchCard);
		for (int i = 0; i < 7; i++)
		{
			GameObject psGO = UnityEngine.Object.Instantiate(position: new Vector3(base.gameObject.transform.position.x + UnityEngine.Random.Range(-1f, 1f), base.gameObject.transform.position.y + UnityEngine.Random.Range(-0.65f, 0.65f), base.gameObject.transform.position.z - 1.5f), original: burstPS, rotation: Quaternion.identity);
			psGO.layer = 8;
			if (fireworkSound != null)
			{
				SoundManager.instance.PlaySound(fireworkSound);
			}
			yield return new WaitForSeconds(0.6f);
		}
	}

	private void FirstScratchCallback(ScratcherScript iScratchScript)
	{
		currentScratcher = iScratchScript;
		isScratchingOnePad = true;
		int nextRandomPrizeIndex = GetNextRandomPrizeIndex();
		Reward reward = allScratchSlots[nextRandomPrizeIndex];
		allScratchSlots[nextRandomPrizeIndex].isCollected = true;
		UpdateDropChanceArray();
		int num = nextRandomPrizeIndex;
		if (num >= 8)
		{
			num = 1;
		}
		else if (num >= 6)
		{
			num = 0;
		}
		switch (num)
		{
		case 0:
			iScratchScript.ShowGrandPrize();
			break;
		case 1:
			iScratchScript.SetPrizeSprite("inventorySecondPrize");
			break;
		default:
			if (reward.GetRewardID() == RewardID.WeaponPart)
			{
				string text = reward.GetWeaponPartID().ToString();
				iScratchScript.SetPrizeSprite("inventory" + text);
			}
			else
			{
				string text2 = reward.GetRewardID().ToString();
				iScratchScript.SetPrizeSprite("inventory" + text2);
				iScratchScript.SetPrizeAmount(reward.GetRewardCount());
			}
			break;
		}
		scratchPadReward.Add(iScratchScript, nextRandomPrizeIndex);
		MoveHighlightToPad(iScratchScript);
		ShowHighlight(iShow: true);
	}

	private void RewardUser(ScratchPrizeRowScript iPrizeRowScript)
	{
		int num = Array.IndexOf(prizeRows, iPrizeRowScript);
		Vector3 position = new Vector3(1.134f, iPrizeRowScript.gameObject.transform.position.y, iPrizeRowScript.gameObject.transform.position.z);
		rewardPS.transform.position = position;
		rewardPS.transform.parent = base.gameObject.transform;
		Vector3 iPosition = rewardAnimationEndPoint.transform.position - base.gameObject.transform.position;
		GHTool.MoveTo(rewardPS, iPosition, 0.8f, 0f, EZAnimation.EASING_TYPE.Linear, null, RewardAnimationComplete);
		ShowRewardPS(iShow: true);
		switch (num)
		{
		case 0:
			grandPrizeHighlight.gameObject.SetActive(value: true);
			break;
		case 1:
			secondPrizeHighlight.gameObject.SetActive(value: true);
			break;
		}
		StartCoroutine(WaitAndThenReward(allRewards[num]));
	}

	private void RewardAnimationComplete(EZAnimation iAnim)
	{
		ShowRewardPS(iShow: false);
	}

	private IEnumerator WaitAndThenReward(Reward iReward)
	{
		yield return new WaitForSeconds(0.8f);
		Vector3 explodePos = rewardAnimationEndPoint.transform.position - base.gameObject.transform.position;
		explodePos.z = -26f;
		if (iReward.GetRewardID() == RewardID.Coins)
		{
			GameModel.instance.AddCoins(iReward.GetRewardCount(), IncomeType.ScratchGamePaidPlay);
		}
		else if (iReward.GetRewardID() == RewardID.Diamonds)
		{
			GameModel.instance.AddDiamonds(iReward.GetRewardCount(), IncomeType.ScratchGamePaidPlay);
		}
		else if (iReward.GetRewardID() == RewardID.Hearts)
		{
			GameModel.instance.AddHearts(iReward.GetRewardCount(), IncomeType.ScratchGamePaidPlay);
		}
		else if (iReward.GetRewardID() == RewardID.WeaponPart)
		{
			GameModel.instance.weaponModel.IncrementWeaponPart(iReward.GetWeaponPartID());
		}
		else if (iReward.GetRewardID() == RewardID.JoeBadge)
		{
			GameModel.instance.weaponModel.IncrementWeaponPart(WeaponPartID.JoeBadge);
		}
		SoundManager.instance.PlaySound(SoundEnum.soundImpact16);
	}

	private void GetNextRandomCard()
	{
		isHighChanceCard = false;
		for (int i = 0; i < 9; i++)
		{
			switch (i)
			{
			case 6:
			case 7:
				allScratchSlots[i] = Reward.CreateReward(allScratchSlots[0]);
				if (allScratchSlots[i].GetWeightInDiamonds() > DEFAULT_SLOT_VALUES[i])
				{
					allScratchSlots[i].SetWeightAdjustment(DEFAULT_SLOT_VALUES[i]);
				}
				break;
			case 8:
				allScratchSlots[i] = Reward.CreateReward(allScratchSlots[1]);
				if (allScratchSlots[i].GetWeightInDiamonds() > DEFAULT_SLOT_VALUES[i])
				{
					allScratchSlots[i].SetWeightAdjustment(DEFAULT_SLOT_VALUES[i]);
				}
				break;
			default:
				allScratchSlots[i] = Reward.CreateReward(i);
				break;
			}
			if (i < 6)
			{
				allRewards[i] = allScratchSlots[i];
			}
			if (!CheckIfNeedToDoEasyWeaponPart())
			{
				continue;
			}
			bool flag = false;
			if (allScratchSlots[0].rewardID == RewardID.JoeBadge)
			{
				if (i == 0 || i == 6 || i == 7)
				{
					flag = true;
				}
			}
			else if (i >= 1 && allScratchSlots[1].rewardID == RewardID.WeaponPart && (i == 1 || i == 8))
			{
				flag = true;
			}
			if (flag)
			{
				isHighChanceCard = true;
				allScratchSlots[i].SetWeightAdjustment(GameModel.instance.serverVars.highChanceScratchedPartWeight);
			}
		}
		UpdateDropChanceArray();
	}

	private bool CheckIfNeedToDoEasyWeaponPart()
	{
		bool result = false;
		if (GameModel.instance.playerModel.playerInfo.scratchCardHighChanceCount < GameModel.instance.serverVars.highChanceScratchMaxCount)
		{
			result = true;
		}
		return result;
	}

	private void DoTestCollectNextPrize()
	{
		int nextRandomPrizeIndex = GetNextRandomPrizeIndex();
		Reward reward = allScratchSlots[nextRandomPrizeIndex];
		reward.isCollected = true;
		UpdateDropChanceArray();
		Debug.LogError("Collected:" + reward.ToString());
	}

	private int GetNextRandomPrizeIndex()
	{
		int result = 0;
		float num = UnityEngine.Random.Range(0f, 1f);
		for (int i = 0; i < scratchSlotWeightsArray.Length; i++)
		{
			if (num < scratchSlotWeightsArray[i])
			{
				result = i;
				break;
			}
		}
		return result;
	}

	private void UpdateDropChanceArray()
	{
		float num = 0f;
		for (int i = 0; i < allScratchSlots.Length; i++)
		{
			if (allScratchSlots[i].isCollected)
			{
				scratchSlotWeightsArray[i] = 0f;
			}
			else
			{
				scratchSlotWeightsArray[i] = 1f / allScratchSlots[i].GetWeightInDiamonds();
			}
			num += scratchSlotWeightsArray[i];
		}
		float num2 = 0f;
		for (int j = 0; j < scratchSlotWeightsArray.Length; j++)
		{
			float num3 = scratchSlotWeightsArray[j] / num;
			scratchSlotWeightsArray[j] = num2 + num3;
			num2 = scratchSlotWeightsArray[j];
		}
	}
}
