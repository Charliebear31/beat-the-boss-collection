using System;
using System.Collections;
using PlayHaven;
using UnityEngine;

public class GHPlayHavenScript : MonoBehaviour
{
	public bool needToSendClick;

	public AdsCompanyName placementCompany;

	public string gameName = string.Empty;

	private float CHECK_WAIT = 1f;

	private bool isShowingPlacement;

	private static DateTime appPausedTime;

	private TimeSpan pauseDur;

	private bool hasPaused;

	private void OnPlayHavenRewardGiven(Reward reward)
	{
	}

	private void OnPlayHavenContentDismissed()
	{
		isShowingPlacement = false;
		StartCoroutine(CheckIfNeedToReward());
	}

	private IEnumerator CheckIfNeedToReward()
	{
		yield return new WaitForSeconds(CHECK_WAIT);
		if (hasPaused)
		{
			pauseDur = DateTime.Now - appPausedTime - TimeSpan.FromSeconds(CHECK_WAIT);
			MonoBehaviour.print("ghlog: PlayHaven dismiss call to:" + base.gameObject.name + ", dur:" + pauseDur);
			MonoBehaviour.print("ghlog: paus time:" + appPausedTime);
			if (pauseDur > TimeSpan.FromSeconds(GameController.instance.saveFile.playHavenFreeCoinWaitTime))
			{
				GameController.instance.RewardPlayHaven(base.gameObject.name);
			}
			if (needToSendClick)
			{
				if (placementCompany == AdsCompanyName.Storm8)
				{
					StartCoroutine(GameController.instance.Storm8Click(gameName, 1));
				}
				else if (placementCompany == AdsCompanyName.PocketGems)
				{
					StartCoroutine(GameController.instance.PocketGemsClick(gameName));
				}
			}
		}
		hasPaused = false;
	}

	public void ShowPlacement()
	{
		if (Application.isEditor)
		{
			MonoBehaviour.print("dismissing playHaven in editor:" + base.gameObject.name);
		}
		else if (!isShowingPlacement)
		{
			if (placementCompany == AdsCompanyName.Storm8)
			{
				StartCoroutine(SendFirstStorm8Soon());
			}
			isShowingPlacement = true;
			base.gameObject.SendMessage("RequestPlayHavenContent");
			hasPaused = false;
		}
	}

	private IEnumerator SendFirstStorm8Soon()
	{
		yield return new WaitForSeconds(1f);
		if (isShowingPlacement)
		{
			StartCoroutine(GameController.instance.Storm8Click(gameName, 0));
		}
	}

	private void OnApplicationPause(bool pause)
	{
		if (isShowingPlacement && pause)
		{
			hasPaused = true;
			appPausedTime = DateTime.Now;
		}
	}
}
