using UnityEngine;

public class CoinTossWeaponScript : FruitWeaponScript
{
	private bool alreadyHit;

	protected override void OnCollisionEnter(Collision collision)
	{
		if (!alreadyHit && collision.gameObject.tag == "BodyPart")
		{
			alreadyHit = true;
			MakeBossDoRandomActions();
		}
	}

	private void MakeBossDoRandomActions()
	{
		BossController currentBossRef = GameController.instance.currentBossRef;
		if (!(currentBossRef != null))
		{
			return;
		}
		float value = Random.value;
		if (!((double)value < 0.3))
		{
			return;
		}
		float value2 = Random.value;
		if ((double)value2 < 0.6)
		{
			new MessageMakeBossDizzy();
		}
		else if ((double)value2 < 0.9)
		{
			if ((double)Random.value < 0.8)
			{
				currentBossRef.MakeBossLaugh(iIsShort: true);
			}
			else
			{
				currentBossRef.MakeBossLaugh(iIsShort: false);
			}
		}
		else
		{
			currentBossRef.MakeBossPuke();
		}
	}
}
