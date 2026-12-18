using System.Collections;
using UnityEngine;

public class DiamondScript : CoinScript
{
	protected override IEnumerator DestroySoon()
	{
		new MessageAddDiamond(0f);
		yield return new WaitForSeconds(CoinScript.FLY_TIME);
		new MessageAddDiamond(coinAmount);
		GHUtility.PlaySound(dingSound);
		Object.Destroy(base.gameObject);
	}
}
