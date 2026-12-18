using UnityEngine;

public class AutoRotate : MonoBehaviour
{
	public float rotateSpeedX;

	public float rotateSpeedY;

	public float rotateSpeedZ = 90f;

	public bool RotateFlag = true;

	private void Start()
	{
	}

	private void Update()
	{
		if (RotateFlag)
		{
			Vector3 vector = new Vector3(rotateSpeedX, rotateSpeedY, rotateSpeedZ);
			base.transform.Rotate(vector * Time.deltaTime);
		}
	}
}
