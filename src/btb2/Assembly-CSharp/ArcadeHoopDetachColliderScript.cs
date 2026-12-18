using UnityEngine;

public class ArcadeHoopDetachColliderScript : MonoBehaviour
{
	public GameObject hoopPrefab;

	public AudioClip detachSound;

	protected virtual void OnTriggerEnter(Collider iCollider)
	{
		if (!(iCollider.gameObject.tag == GHConst.TAG_BODY_PART) || !(hoopPrefab != null))
		{
			return;
		}
		ArcadeHoopStageObjectScript component = hoopPrefab.GetComponent<ArcadeHoopStageObjectScript>();
		if (component != null && component.checkBossInHoop())
		{
			component.DetachBossFromHoop();
			if (detachSound != null)
			{
				GHTool.PlaySound(detachSound, PlayScene.instance.GetBossHeadTransform().position);
			}
		}
	}
}
