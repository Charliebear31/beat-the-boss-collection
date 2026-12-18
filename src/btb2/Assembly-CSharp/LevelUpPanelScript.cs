using System.Collections;
using UnityEngine;

public class LevelUpPanelScript : MonoBehaviour
{
	public AudioClip levelUpSound;

	public GameObject RankText;

	public GameObject LevelText;

	public GameObject RewardText;

	public GameObject NewRankText;

	public GameObject StarTrail;

	public SpriteText congratulationText;

	public SpriteText bonusText;

	public GameObject panelObjects;

	public GameObject panelLocation;

	public GameObject psLeft;

	public GameObject psRight;

	private void Start()
	{
		SetFont();
		bonusText.Text = Localization.GetLocalizedString(123);
		congratulationText.Text = Localization.GetLocalizedString(124);
		GHTool.PlaySound(levelUpSound);
		GHTool.ScaleTo(base.gameObject, new Vector3(1f, 1f, 1f), 0.5f, EZAnimation.EASING_TYPE.BounceOut);
		GameModel.instance.adsHandler.NotifyLevelUpPanelShowing();
		if (GameModel.screenRatioHUD == ScreenRatioHUD.iPhoneNarrow)
		{
			panelLocation.gameObject.transform.localPosition = new Vector3(-0.850999f, -0.2563843f, 0f);
		}
		else if (GameModel.screenRatioHUD == ScreenRatioHUD.iPad)
		{
			panelLocation.gameObject.transform.localPosition = new Vector3(-0.798f, -0.3389f, 0f);
		}
		else if (GameModel.screenRatioHUD == ScreenRatioHUD.android1_6)
		{
			panelLocation.gameObject.transform.localPosition = new Vector3(-0.850999f, -0.2563843f, 0f);
		}
	}

	private void Update()
	{
	}

	private void SetFont()
	{
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetLevelUpPanelCongratulationFont(congratulationText);
		fontModel.SetLevelUpPanelBonusLabelFont(bonusText);
		fontModel.SetLevelUpPanelRankFont(RankText.GetComponent<SpriteText>());
		fontModel.SetLevelUpPanelRankFont(NewRankText.GetComponent<SpriteText>());
	}

	public void InitLevelUpPanel(int iLevel)
	{
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		string rankTitle = playerInfo.GetRankTitle(iLevel - 1);
		string rankTitle2 = playerInfo.GetRankTitle();
		int levelUpReward = playerInfo.GetLevelUpReward(iLevel);
		SetNewRank(rankTitle2, rankTitle);
		SetNewLevel(iLevel);
		SetNewReward(levelUpReward);
	}

	public void SetNewRank(string iRank, string ioldRank)
	{
		if (ioldRank != null)
		{
			RankText.GetComponent<SpriteText>().Text = ioldRank.ToString().ToUpper();
		}
		else
		{
			RankText.GetComponent<SpriteText>().Text = string.Empty;
		}
		StartCoroutine(AnimateRankChange(iRank, ioldRank));
	}

	private IEnumerator AnimateRankChange(string iRank, string ioldRank)
	{
		yield return new WaitForSeconds(0.5f);
		GHTool.MoveTo(panelObjects, panelLocation.gameObject.transform.localPosition, 0.3f, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
		yield return new WaitForSeconds(1.7f);
		Vector3 origPos = RankText.gameObject.transform.localPosition;
		Vector3 ipos = RankText.gameObject.transform.localPosition;
		ipos.y -= 0.1f;
		float timeToChange = 1f;
		float timeIntervalToChange = 0.01f;
		float colorChangeIntervals = timeToChange / timeIntervalToChange;
		Color orangeColor = RankText.GetComponent<SpriteText>().Color;
		float colorDiffr = 0f;
		float colorDiffg = 0f;
		float colorDiffb = 0f;
		float colorDiffa = 1f / colorChangeIntervals;
		NewRankText.GetComponent<SpriteText>().Text = iRank.ToString().ToUpper();
		Vector3 iPSposStart = RankText.gameObject.transform.localPosition;
		iPSposStart.x -= 0.5f;
		iPSposStart.z -= 0.1f;
		Vector3 iPSposEnd = RankText.gameObject.transform.localPosition;
		iPSposEnd.x += 0.7f;
		iPSposEnd.z -= 0.1f;
		GameObject instantPS = Object.Instantiate(StarTrail, psLeft.gameObject.transform.position, Quaternion.identity) as GameObject;
		instantPS.transform.parent = base.gameObject.transform;
		yield return new WaitForSeconds(0.1f);
		GHTool.MoveTo(instantPS.gameObject, psRight.gameObject.transform.localPosition, 0.1f, 0f, EZAnimation.EASING_TYPE.ExponentialOut, null, null);
		yield return new WaitForSeconds(0.1f);
		GHTool.MoveTo(RankText.gameObject, ipos, 0.4f, 0f, EZAnimation.EASING_TYPE.ExponentialOut, null, null);
		GHTool.MoveTo(NewRankText.gameObject, origPos, 0.6f, 0f, EZAnimation.EASING_TYPE.ExponentialIn, null, null);
		for (int i = 0; (float)i < colorChangeIntervals; i++)
		{
			NewRankText.GetComponent<SpriteText>().Color = PlayColorChangeAction(NewRankText.GetComponent<SpriteText>().color, colorDiffr, colorDiffb, colorDiffg, colorDiffa, isAddValues: true);
			RankText.GetComponent<SpriteText>().Color = PlayColorChangeAction(RankText.GetComponent<SpriteText>().color, colorDiffr, colorDiffb, colorDiffg, colorDiffa * 5f, isAddValues: false);
			yield return new WaitForSeconds(timeIntervalToChange);
		}
	}

	public Color PlayColorChangeAction(Color iColor, float colorDiffr, float colorDiffb, float colorDiffg, float colorDiffa, bool isAddValues)
	{
		if (isAddValues)
		{
			iColor.r += colorDiffr;
			iColor.b += colorDiffb;
			iColor.g += colorDiffg;
			iColor.a += colorDiffa;
		}
		else
		{
			iColor.r -= colorDiffr;
			iColor.b -= colorDiffb;
			iColor.g -= colorDiffg;
			iColor.a -= colorDiffa;
		}
		return iColor;
	}

	public void SetNewLevel(int iLevel)
	{
		LevelText.GetComponent<SpriteText>().text = string.Empty + iLevel;
	}

	public void SetNewReward(int iReward)
	{
		GameModel.instance.AddDiamonds(iReward, 10f, IncomeType.LevelUp);
		StartCoroutine(AnimateRewardNumber(iReward, 1f));
	}

	private IEnumerator AnimateRewardNumber(int iReward, float iTime)
	{
		float timeIntervalToChange = 0.01f;
		float changeIntervals = iTime / timeIntervalToChange;
		for (int i = 0; (float)i < changeIntervals; i++)
		{
			RewardText.GetComponent<SpriteText>().Text = string.Empty + Mathf.FloorToInt((float)iReward / changeIntervals * (float)i);
			yield return new WaitForSeconds(timeIntervalToChange);
		}
		RewardText.GetComponent<SpriteText>().Text = string.Empty + iReward;
	}
}
