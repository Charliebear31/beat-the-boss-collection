using UnityEngine;

public class C4TriggerScript : MonoBehaviour
{
	private void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			Vector3 position = base.transform.position;
			position.x *= -1f;
			base.transform.parent.transform.position = position;
		}
	}
}
