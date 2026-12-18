using UnityEngine;

public class PlaygroundSeesawColliderScript : MonoBehaviour
{
	public GameObject seesawPrefab;

	private int chanceToAutoFlip = 18;

	protected virtual void OnCollisionEnter(Collision iCollision)
	{
		if (Random.Range(1, 20) > chanceToAutoFlip && iCollision.gameObject.tag == GHConst.TAG_BODY_PART && seesawPrefab != null)
		{
			PlaygroundSeesawScript component = seesawPrefab.GetComponent<PlaygroundSeesawScript>();
			if (component != null && !component.checkSeesaw())
			{
				component.flipSeesaw();
			}
		}
	}
}
