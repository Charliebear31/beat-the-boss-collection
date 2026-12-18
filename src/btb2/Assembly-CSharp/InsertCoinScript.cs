using UnityEngine;

public class InsertCoinScript : MonoBehaviour
{
	public float coinChargedAmount;

	protected virtual void Start()
	{
	}

	protected virtual void Update()
	{
	}

	public virtual void InsertCoinAction()
	{
		GameModel.instance.SpendCoins(coinChargedAmount);
		GHTool.PlaySound(Sound.soundPurchase);
	}
}
