using System;
using System.Collections;
using UnityEngine;

public class CoinDiamondDisplayScript : MonoBehaviour
{
	public SpriteText coinText;

	public SpriteText diamondText;

	public SpriteText reviveText;

	private float currentCoinDisplay;

	private float currentDiamondDisplay;

	private float currentReviveDisplay;

	private static float MIN_COIN_ANIMATION = 4f;

	private static float TOTAL_ANIMATION_TIME = 0.2f;

	private static float DELAY_PER_INCREMENT = 0.02f;

	private static float TOTAL_INCREMENTS = TOTAL_ANIMATION_TIME / DELAY_PER_INCREMENT;

	private void Start()
	{
		currentCoinDisplay = GameModel.instance.playerModel.playerInfo.GetCoins();
		currentDiamondDisplay = GameModel.instance.playerModel.playerInfo.GetDiamonds();
		currentReviveDisplay = GameModel.instance.playerModel.playerInfo.GetRevives();
		SetCoinText((int)GameModel.instance.playerModel.playerInfo.GetCoins());
		SetDiamondText((int)GameModel.instance.playerModel.playerInfo.GetDiamonds());
		SetReviveText(GameModel.instance.playerModel.playerInfo.GetRevives());
		GameModel.updateCoinsDelegate = (GameModel.UpdateCoinsDelegate)Delegate.Combine(GameModel.updateCoinsDelegate, new GameModel.UpdateCoinsDelegate(UpdateCoinsHandler));
		GameModel.updateDiamondsDelegate = (GameModel.UpdateDiamondsDelegate)Delegate.Combine(GameModel.updateDiamondsDelegate, new GameModel.UpdateDiamondsDelegate(UpdateDiamondsHandler));
		GameModel.updateHeartsDelegate = (GameModel.UpdateHeartsDelegate)Delegate.Combine(GameModel.updateHeartsDelegate, new GameModel.UpdateHeartsDelegate(UpdateHeartsHandler));
	}

	private void SetCoinText(int iAmount)
	{
		if (coinText != null)
		{
			coinText.Text = iAmount.ToString();
		}
	}

	private void SetDiamondText(int iAmount)
	{
		if (diamondText != null)
		{
			diamondText.Text = iAmount.ToString();
		}
	}

	private void SetReviveText(int iAmount)
	{
		if (reviveText != null)
		{
			reviveText.Text = iAmount.ToString();
		}
	}

	private void OnDestroy()
	{
		GameModel.updateCoinsDelegate = (GameModel.UpdateCoinsDelegate)Delegate.Remove(GameModel.updateCoinsDelegate, new GameModel.UpdateCoinsDelegate(UpdateCoinsHandler));
		GameModel.updateDiamondsDelegate = (GameModel.UpdateDiamondsDelegate)Delegate.Remove(GameModel.updateDiamondsDelegate, new GameModel.UpdateDiamondsDelegate(UpdateDiamondsHandler));
		GameModel.updateHeartsDelegate = (GameModel.UpdateHeartsDelegate)Delegate.Remove(GameModel.updateHeartsDelegate, new GameModel.UpdateHeartsDelegate(UpdateHeartsHandler));
	}

	protected void UpdateCoinsHandler(float iCoins)
	{
		if (base.gameObject.activeInHierarchy)
		{
			StopCoroutine("WaitAndUpdateCoins");
			StartCoroutine("WaitAndUpdateCoins", iCoins);
		}
	}

	private IEnumerator WaitAndUpdateCoins(float iCoins)
	{
		float endCoinAmount = GameModel.instance.playerModel.playerInfo.GetCoins();
		float incrementPerDelay = (endCoinAmount - currentCoinDisplay) / TOTAL_INCREMENTS;
		if (Math.Abs(iCoins) >= MIN_COIN_ANIMATION)
		{
			for (int i = 0; (float)i < TOTAL_INCREMENTS; i++)
			{
				currentCoinDisplay += incrementPerDelay;
				int newInt = (int)currentCoinDisplay;
				SetCoinText(newInt);
				yield return new WaitForSeconds(DELAY_PER_INCREMENT);
			}
		}
		SetCoinText((int)endCoinAmount);
		currentCoinDisplay = endCoinAmount;
	}

	protected void UpdateDiamondsHandler(float iDiamonds)
	{
		if (base.gameObject.activeInHierarchy)
		{
			StopCoroutine("WaitAndUpdateDiamonds");
			StartCoroutine("WaitAndUpdateDiamonds", iDiamonds);
		}
	}

	private IEnumerator WaitAndUpdateDiamonds(float iDiamonds)
	{
		float endDiamondAmount = GameModel.instance.playerModel.playerInfo.GetDiamonds();
		float incrementPerDelay = (endDiamondAmount - currentDiamondDisplay) / TOTAL_INCREMENTS;
		if (Math.Abs(iDiamonds) >= MIN_COIN_ANIMATION)
		{
			for (int i = 0; (float)i < TOTAL_INCREMENTS; i++)
			{
				currentDiamondDisplay += incrementPerDelay;
				int newInt = (int)currentDiamondDisplay;
				SetDiamondText(newInt);
				yield return new WaitForSeconds(DELAY_PER_INCREMENT);
			}
		}
		SetDiamondText((int)endDiamondAmount);
		currentDiamondDisplay = endDiamondAmount;
	}

	protected void UpdateHeartsHandler(int iRevives)
	{
		if (base.gameObject.activeInHierarchy)
		{
			StopCoroutine("WaitAndUpdateHearts");
			StartCoroutine("WaitAndUpdateHearts", iRevives);
		}
	}

	private IEnumerator WaitAndUpdateHearts(float iRevives)
	{
		float endReviveAmount = GameModel.instance.playerModel.playerInfo.GetRevives();
		float incrementPerDelay = (endReviveAmount - currentReviveDisplay) / TOTAL_INCREMENTS;
		if (Math.Abs(iRevives) >= MIN_COIN_ANIMATION)
		{
			for (int i = 0; (float)i < TOTAL_INCREMENTS; i++)
			{
				currentReviveDisplay += incrementPerDelay;
				int newInt = (int)currentReviveDisplay;
				SetReviveText(newInt);
				yield return new WaitForSeconds(DELAY_PER_INCREMENT);
			}
		}
		SetReviveText((int)endReviveAmount);
		currentReviveDisplay = endReviveAmount;
	}
}
