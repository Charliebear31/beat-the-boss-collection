using System.Collections;
using UnityEngine;

public class VampireStakeWeaponScript : ArrowWeaponScript
{
	public tk2dSprite crossSprite;

	public GameObject bigBloodOnImpact;

	protected override void Start()
	{
		base.Start();
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		if (iCollision.gameObject.tag == "BodyPart")
		{
			GameController.instance.InstantiatePS(bigBloodOnImpact, iCollision.transform.position, Quaternion.identity);
			StartCoroutine(GlowCross(iCollision));
			BossController currentBossRef = GameController.instance.currentBossRef;
			if (currentBossRef != null)
			{
				ChangeBossColor(currentBossRef.costumeType);
			}
		}
		else
		{
			crossSprite.renderer.enabled = false;
		}
	}

	private void ChangeBossColor(CostumeType iCostumeType)
	{
		Color color = new Color(0.96f, 0.5f, 1f, 1f);
		switch (iCostumeType)
		{
		case CostumeType.BossAmber:
			color = new Color(0.54f, 0.03f, 0.03f, 0.5f);
			break;
		case CostumeType.BossDavid:
			color = new Color(0.96f, 0.5f, 1f, 0.5f);
			break;
		case CostumeType.BossJoe:
			color = new Color(0.58f, 0.73f, 0.56f, 0.5f);
			break;
		case CostumeType.BossDmitry:
			color = new Color(0.84f, 0.96f, 0.27f, 0.5f);
			break;
		case CostumeType.BossHeather:
			color = new Color(0.5f, 0.5f, 0.5f, 0.5f);
			break;
		case CostumeType.BossJin:
			color = new Color(0.4f, 0.71f, 0.125f, 0.5f);
			break;
		case CostumeType.BossRosenberg:
			color = new Color(0.46f, 0.66f, 0.8f, 0.5f);
			break;
		case CostumeType.BossVampireJoe:
			color = new Color(0.46f, 0.66f, 0.8f, 0.5f);
			break;
		}
		float num = 0.04f;
		num *= (float)(currentLevel + 1);
		if (GameController.instance.isSuperMode)
		{
			num = 0.1f;
		}
		if (bossHead != null)
		{
			Color color2 = bossHead.GetComponent<tk2dBaseSprite>().color;
			if (color2.r > color.r)
			{
				color2.r -= num;
			}
			if (color2.b > color.b)
			{
				color2.b -= num;
			}
			if (color2.g > color.g)
			{
				color2.g -= num;
			}
			if (color2.a > color.a)
			{
				color2.a -= num;
			}
			GameController.instance.ghTool.setNewColor(bossHead.GetComponent<tk2dBaseSprite>(), color2);
		}
	}

	private IEnumerator GlowCross(Collision iCollision)
	{
		float REPEAT = 12f;
		float INTERVAL_DURATION = 0.6f;
		Color color = crossSprite.color;
		color.a = 0f;
		crossSprite.color = color;
		for (int i = 0; (float)i < REPEAT; i++)
		{
			GameController.instance.ghTool.FadeTo(crossSprite.gameObject, 1f, INTERVAL_DURATION / 2f);
			yield return new WaitForSeconds(INTERVAL_DURATION / 2f);
			GameController.instance.ghTool.FadeTo(crossSprite.gameObject, 0.2f, INTERVAL_DURATION / 2f);
			yield return new WaitForSeconds(INTERVAL_DURATION / 2f);
		}
		color.a = 0f;
		crossSprite.color = color;
	}
}
