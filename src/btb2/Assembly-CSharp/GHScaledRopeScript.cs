using UnityEngine;

public class GHScaledRopeScript : MonoBehaviour
{
	public GameObject StartPoint;

	public GameObject EndPoint;

	public float offSetScale = 12f;

	public float localYOffset;

	public float pointBetween = 0.5f;

	public double updateRate = 0.2;

	private double timestamp;

	public bool autoScale;

	public bool worldScale;

	private void Start()
	{
	}

	private void Update()
	{
		if ((double)Time.fixedTime - timestamp > updateRate && autoScale)
		{
			timestamp = Time.time;
			if (worldScale)
			{
				RescaleRopeWorld();
			}
			else
			{
				RescaleRope();
			}
		}
	}

	public void RetractRope()
	{
		Vector3 localPosition = (EndPoint.transform.localPosition - StartPoint.transform.localPosition) * 0.5f;
		localPosition.x = 0f;
		localPosition.y = localPosition.y + StartPoint.transform.localPosition.y + localYOffset;
		localPosition.z = 0.001544535f;
		base.gameObject.transform.localPosition = localPosition;
		Vector3 localScale = base.transform.localScale;
		localScale.x = 1f;
		localScale.y = 0f;
		localScale.z = 1f;
		base.transform.localScale = localScale;
	}

	public void RescaleRope()
	{
		Vector3 localPosition = (EndPoint.transform.localPosition + StartPoint.transform.localPosition) * pointBetween;
		localPosition.x = 0f;
		localPosition.y = localPosition.y + StartPoint.transform.localPosition.y + localYOffset;
		localPosition.z = 0.001544535f;
		base.gameObject.transform.localPosition = localPosition;
		double num = StartPoint.gameObject.transform.position.x - EndPoint.gameObject.transform.position.x;
		double num2 = StartPoint.gameObject.transform.position.y - EndPoint.gameObject.transform.position.y;
		double num3 = num * num + num2 * num2;
		double num4 = 1.0 / 64.0;
		double num5 = (double)Mathf.Sqrt((float)num3) / num4;
		Vector3 localScale = base.transform.localScale;
		localScale.x = 1f;
		localScale.y = 1f * (float)num5 + offSetScale;
		localScale.z = 1f;
		base.transform.localScale = localScale;
	}

	public void RescaleRopeWorld()
	{
		Vector3 position = (EndPoint.transform.position - StartPoint.transform.position) * 0.5f;
		base.gameObject.transform.position = position;
		Quaternion rotation = Quaternion.LookRotation(EndPoint.transform.position - StartPoint.transform.position, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		base.transform.rotation = rotation;
		double num = StartPoint.gameObject.transform.position.x - EndPoint.gameObject.transform.position.x;
		double num2 = StartPoint.gameObject.transform.position.y - EndPoint.gameObject.transform.position.y;
		double num3 = num * num + num2 * num2;
		double num4 = 1.0 / 64.0;
		double num5 = (double)Mathf.Sqrt((float)num3) / num4;
		Vector3 localScale = base.transform.localScale;
		localScale.x = 1f;
		localScale.y = 1f * (float)num5 + offSetScale;
		localScale.z = 1f;
		base.transform.localScale = localScale;
	}
}
