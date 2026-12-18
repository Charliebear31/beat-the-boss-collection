using UnityEngine;

public class AutoScaleSpriteScript : MonoBehaviour
{
	public float scaleTime = 0.5f;

	public Vector3 scaleMax = Vector3.one;

	public Vector3 scaleMin = Vector3.zero;

	protected float scaleTimer;

	public bool autostart = true;

	private bool scalingDown = true;

	public EZAnimation.EASING_TYPE easingType = EZAnimation.EASING_TYPE.QuadraticIn;

	private void Start()
	{
		if (autostart)
		{
			scaleTimer = scaleTime;
		}
	}

	private void Update()
	{
		scaleTimer += Time.deltaTime;
		if (scaleTimer > scaleTime)
		{
			if (scalingDown)
			{
				GHTool.ScaleTo(base.gameObject, scaleMin, scaleTime, 0f, easingType, null, null);
				scalingDown = false;
			}
			else
			{
				GHTool.ScaleTo(base.gameObject, scaleMax, scaleTime, 0f, easingType, null, null);
				scalingDown = true;
			}
			scaleTimer = 0f;
		}
	}
}
