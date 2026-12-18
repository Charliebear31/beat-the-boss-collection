public class PlaygroundTruckInsertCoinScript : InsertCoinScript
{
	public override void InsertCoinAction()
	{
		if (GameModel.instance.HasEnoughCoins(coinChargedAmount))
		{
			base.InsertCoinAction();
			PlaygroundTruckScript component = base.gameObject.GetComponent<PlaygroundTruckScript>();
			if (component != null)
			{
				component.ShowIceCreamCone();
			}
		}
		else
		{
			PlayScene.instance.GetCurrentBoss().PlayNeedCashAction();
		}
	}
}
