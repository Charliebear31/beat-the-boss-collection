using UnityEngine;

public class OutterWallScript : MonoBehaviour
{
	private void Start()
	{
	}

	private void Update()
	{
	}

	protected virtual void OnTriggerEnter(Collider iCollision)
	{
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			BodyPart component = iCollision.gameObject.GetComponent<BodyPart>();
			if (component != null)
			{
				component.DisableColliderShortly();
			}
		}
	}
}
