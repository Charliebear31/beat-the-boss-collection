using UnityEngine;

public class BlowfishCustomizationIconScript : MonoBehaviour
{
	public GameObject eye;

	public float eyemovement = 0.05f;

	public float eyeRadius = 0.038f;

	public Transform eyeCenter;

	protected Vector3 eyeInitPosition = Vector3.zero;

	protected Vector3 eyePosition = Vector3.zero;

	protected Vector3 lastMovement = Vector3.zero;

	protected virtual void Start()
	{
		if (eye != null && eyeCenter != null)
		{
			eyeInitPosition = eyeCenter.localPosition;
			eyePosition = eyeInitPosition;
		}
	}

	protected virtual void FixedUpdate()
	{
		MoveEye();
	}

	protected virtual void MoveEye()
	{
		if (eye != null && eyeCenter != null)
		{
			eyeInitPosition = eyeCenter.localPosition;
			Vector3 vector = new Vector3(Random.value, Random.value, 0f);
			double num = 0.5;
			double num2 = 0.5;
			if (lastMovement.x > 0f)
			{
				num = 0.25;
			}
			else if (lastMovement.x < 0f)
			{
				num = 0.75;
			}
			if (lastMovement.y > 0f)
			{
				num2 = 0.25;
			}
			else if (lastMovement.y < 0f)
			{
				num2 = 0.75;
			}
			if ((double)Random.value >= num)
			{
				vector.x *= -1f;
			}
			if ((double)Random.value >= num2)
			{
				vector.y *= -1f;
			}
			vector = vector.normalized * eyemovement;
			eyePosition += vector;
			if (eyePosition.x > eyeInitPosition.x + eyeRadius)
			{
				eyePosition.x = eyeInitPosition.x + eyeRadius;
			}
			if (eyePosition.x < eyeInitPosition.x - eyeRadius)
			{
				eyePosition.x = eyeInitPosition.x - eyeRadius;
			}
			if (eyePosition.y > eyeInitPosition.y + eyeRadius)
			{
				eyePosition.y = eyeInitPosition.y + eyeRadius;
			}
			if (eyePosition.y < eyeInitPosition.y - eyeRadius)
			{
				eyePosition.y = eyeInitPosition.y - eyeRadius;
			}
			lastMovement = eyePosition - eye.transform.localPosition;
			eye.transform.localPosition = eyePosition;
		}
	}
}
