using UnityEngine;

public class PingPongRotationScript : MonoBehaviour
{
	public float rotateTime = 0.5f;

	public Vector3 rotateAmount = Vector3.zero;

	protected float bounceTimer;

	public bool autostart = true;

	public EZAnimation.EASING_TYPE easingType = EZAnimation.EASING_TYPE.QuadraticIn;

	private void Start()
	{
		if (autostart)
		{
			bounceTimer = rotateTime;
		}
	}

	private void Update()
	{
		bounceTimer += Time.deltaTime;
		if (bounceTimer > rotateTime)
		{
			GHTool.RotateBy(base.gameObject, rotateAmount, rotateTime, 0f, easingType, null, null);
			bounceTimer = 0f;
			rotateAmount *= -1f;
		}
	}
}
