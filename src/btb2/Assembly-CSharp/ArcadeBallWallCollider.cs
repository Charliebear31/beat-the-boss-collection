using UnityEngine;

public class ArcadeBallWallCollider : MonoBehaviour
{
	public GameObject ball;

	protected virtual void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.name.Contains("TopWall") && ball != null)
		{
			ball.collider.enabled = false;
		}
		else if (!iCollider.name.Contains("TopWall") && ball != null)
		{
			ball.collider.enabled = true;
		}
	}
}
