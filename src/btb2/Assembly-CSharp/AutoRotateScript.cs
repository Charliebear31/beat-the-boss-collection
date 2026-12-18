using UnityEngine;

public class AutoRotateScript : MonoBehaviour
{
	public float rotateSpeedX;

	public float rotateSpeedY;

	public float rotateSpeedZ = 90f;

	public bool RotateFlag = true;

	public bool doSway;

	public int swayMaxLimit = 10;

	private int swayLimit;

	private bool swayDirection;

	private void Start()
	{
	}

	private void Update()
	{
		if (!RotateFlag)
		{
			return;
		}
		Vector3 vector = new Vector3(rotateSpeedX, rotateSpeedY, rotateSpeedZ);
		base.transform.Rotate(vector * Time.deltaTime);
		if (doSway)
		{
			swayLimit++;
			if (swayLimit > swayMaxLimit)
			{
				swayLimit = 0;
				rotateSpeedZ *= -1f;
			}
		}
	}
}
