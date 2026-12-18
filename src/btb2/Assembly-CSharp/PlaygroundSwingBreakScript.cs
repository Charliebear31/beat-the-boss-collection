using UnityEngine;

public class PlaygroundSwingBreakScript : MonoBehaviour
{
	public PlaygroundSwingTireScript playgroundSwingTireScript;

	private void OnTriggerEnter(Collider iCollider)
	{
		if (!(playgroundSwingTireScript == null) && playgroundSwingTireScript.isBossInSwing && iCollider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
			if (currentBoss != null)
			{
				playgroundSwingTireScript.DetachBossFromSwingNoFlyToScreen();
			}
		}
	}
}
