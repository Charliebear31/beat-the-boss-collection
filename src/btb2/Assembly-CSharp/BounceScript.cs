using UnityEngine;

public class BounceScript : MonoBehaviour
{
	public float bounceTime = 0.5f;

	public Vector3 bounceAmount = Vector3.zero;

	protected float bounceTimer;

	public bool autostart = true;

	private void Start()
	{
		if (autostart)
		{
			bounceTimer = bounceTime;
		}
	}

	private void Update()
	{
		bounceTimer += Time.deltaTime;
		if (bounceTimer > bounceTime)
		{
			GHTool.MoveBy(base.gameObject, bounceAmount, bounceTime, 0f, EZAnimation.EASING_TYPE.SinusoidalOut, null, null);
			bounceTimer = 0f;
			bounceAmount *= -1f;
		}
	}
}
