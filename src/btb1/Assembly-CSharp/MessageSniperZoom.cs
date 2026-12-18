using UnityEngine;

public class MessageSniperZoom : Message
{
	public Transform followTransform;

	public bool zoomIn;

	public MessageSniperZoom(Transform _followTransform, bool _zoomIn)
	{
		followTransform = _followTransform;
		zoomIn = _zoomIn;
		register("MSG_SNIPER_ZOOM");
	}
}
