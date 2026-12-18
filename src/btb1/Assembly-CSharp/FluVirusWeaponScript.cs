using UnityEngine;

public class FluVirusWeaponScript : ArrowWeaponScript
{
	protected override void OnCollisionEnter(Collision collision)
	{
		if (collision.gameObject.name == "FluVirus")
		{
			return;
		}
		base.OnCollisionEnter(collision);
		if (!(collision.gameObject.tag == "BodyPart"))
		{
			return;
		}
		if (bossHead != null)
		{
			Color color = bossHead.GetComponent<tk2dBaseSprite>().color;
			if (color.r > 0.7f)
			{
				color.r -= 0.03f;
			}
			if (color.b > 0.5f)
			{
				color.b -= 0.04f;
			}
			GameController.instance.ghTool.setNewColor(bossHead.GetComponent<tk2dBaseSprite>(), color);
		}
		if (GameController.instance.currentBossRef != null && GameController.instance.currentBossRef.bossState != 0 && GameController.instance.currentBossRef.bossState != BossState.Recovering)
		{
			if (GameController.instance.currentBossRef.currentHP <= damage[currentLevel])
			{
				GameController.instance.currentBossRef.MakeBossPuke();
			}
			else if (criticalMultiplier > 0f && currentLevel > 0)
			{
				GameController.instance.currentBossRef.MakeBossPuke();
			}
		}
	}
}
