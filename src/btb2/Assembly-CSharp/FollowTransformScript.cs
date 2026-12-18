using UnityEngine;

public class FollowTransformScript : MonoBehaviour
{
	private Vector3 originalDiff = Vector3.zero;

	private Transform followTransform;

	public bool followX = true;

	public bool followY = true;

	public bool needToSlerp;

	public float slerpAmount = 2f;

	private void Start()
	{
	}

	public void SetFollowTransform(Transform iTransform)
	{
		if (iTransform != null)
		{
			followTransform = iTransform;
			originalDiff = base.transform.position - followTransform.position;
		}
	}

	private void Update()
	{
		if (followTransform != null)
		{
			Vector3 position = base.transform.position;
			if (followX)
			{
				position.x = followTransform.position.x + originalDiff.x;
			}
			if (followY)
			{
				position.y = followTransform.position.y + originalDiff.y;
			}
			if (needToSlerp)
			{
				base.transform.position = position;
			}
			else
			{
				base.transform.position = Vector3.Slerp(base.transform.position, position, slerpAmount);
			}
		}
	}
}
