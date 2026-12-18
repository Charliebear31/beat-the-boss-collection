using UnityEngine;

public class MessageZoomOnBoss : Message
{
	public float duration;

	public Transform followTransform;

	public MessageZoomOnBoss(float _duration, Transform _followTransform)
	{
		duration = _duration;
		followTransform = _followTransform;
		register("MSG_ZOOM_ON_BOSS");
	}
}
