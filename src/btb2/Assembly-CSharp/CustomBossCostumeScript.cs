using System.IO;
using UnityEngine;

public class CustomBossCostumeScript : MonoBehaviour
{
	public GameObject face;

	private bool allowCustomBoss;

	private void Start()
	{
		base.transform.position = -GHConst.POS_OFF_SCREEN;
		if (File.Exists(GameModel.instance.playerInfo.CUSTOM_FACE_PATH))
		{
			allowCustomBoss = true;
		}
		PlayScene.instance.SwitchBoss(GameModel.instance.playerInfo.customBossCostume);
	}

	private void OnDestroy()
	{
		if (allowCustomBoss)
		{
			BossScript boss = PlayScene.instance.GetBoss();
			if (boss != null && face != null)
			{
				boss.bossID = BossID.BossCustom;
				boss.head.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
				face.transform.parent = boss.head.transform;
				face.transform.localPosition = new Vector3(0f, 0f, -0.02f);
				boss.head.hairGO.SetActive(value: false);
				boss.head.faceAccessoryGO.SetActive(value: false);
				boss.head.expressionSprite.gameObject.SetActive(value: false);
			}
		}
	}
}
