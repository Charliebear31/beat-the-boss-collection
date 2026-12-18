using UnityEngine;

public class UpwardStandupForce : MonoBehaviour
{
	public float StandUpForce = 200f;

	public double updateTime = 0.2;

	private double timestamp;

	private void Start()
	{
	}

	private void Update()
	{
		if ((double)Time.fixedTime - timestamp > updateTime)
		{
			timestamp = Time.time;
			base.gameObject.rigidbody.AddForce(0f, StandUpForce, 0f, ForceMode.Acceleration);
		}
	}
}
