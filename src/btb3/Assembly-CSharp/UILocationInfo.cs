using UnityEngine;

public class UILocationInfo : MonoBehaviour
{
	public enum Anchor
	{
		TopLeft = 1,
		TopCenter,
		TopRight,
		CenterLeft,
		Center,
		CenterRight,
		BottomLeft,
		BottomCenter,
		BottomRight
	}

	public Vector3 Pos_IN = Vector3.zero;

	public Vector3 Pos_OUT = Vector3.zero;

	public Vector3 Pos_IN_IPAD = Vector3.zero;

	public Vector3 Pos_OUT_IPAD = Vector3.zero;

	public Anchor anchor = Anchor.Center;

	public EZAnimation.EASING_TYPE InAnimationType = EZAnimation.EASING_TYPE.Spring;

	public EZAnimation.EASING_TYPE OutAnimationType = EZAnimation.EASING_TYPE.Spring;

	public float animDuration = 0.5f;

	public float delay;

	public bool isOut { get; set; }

	public void Start()
	{
		isOut = true;
	}
}
