using UnityEngine;

public class CameraFollowScript : MonoBehaviour
{
	public float bossBoundX = 1f;

	public float bossBoundY = 1f;

	public float widerBossBoundX;

	public float widerBossBoundY;

	public float minX = -1.5f;

	public float maxX = 1.5f;

	public float minY = -1f;

	public float maxY = 1f;

	public bool followX = true;

	public bool followY = true;

	public ParallaxObjectScript[] backgroundParralaxObjects;

	public bool parallaxX = true;

	public bool parallaxY = true;

	private void Start()
	{
		if (GameModel.screenRatio == ScreenRatio.iPhoneNarrow)
		{
			bossBoundX *= 0.8f;
		}
		else if (GameModel.screenRatio != ScreenRatio.iPhoneWide)
		{
		}
	}

	private void KeepInBounds()
	{
	}
}
