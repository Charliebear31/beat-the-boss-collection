using UnityEngine;

public class ParallaxObjectScript : MonoBehaviour
{
	public float parallaxAmount = 1f;

	public void updateCameraMove(Vector3 cameraDisplacement)
	{
		if (this != null && base.transform != null)
		{
			base.transform.position += cameraDisplacement * parallaxAmount;
		}
	}
}
