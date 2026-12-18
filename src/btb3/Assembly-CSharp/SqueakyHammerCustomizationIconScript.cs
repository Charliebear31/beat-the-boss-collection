using UnityEngine;

public class SqueakyHammerCustomizationIconScript : MonoBehaviour
{
	public float swingAngle = 45f;

	public float swingTime = 0.075f;

	protected float swingTimer;

	protected bool swingingRight;

	private void Update()
	{
		if (swingingRight)
		{
			swingTimer += Time.deltaTime;
			if (swingTimer >= swingTime)
			{
				swingingRight = false;
				swingTimer = swingTime;
			}
			float num = swingTimer / swingTime * swingAngle;
			base.transform.RotateAround(base.transform.position + base.transform.rotation * Vector3.down, Vector3.forward, num - base.transform.rotation.eulerAngles.z);
		}
		else
		{
			swingTimer -= Time.deltaTime;
			if (swingTimer <= 0f - swingTime)
			{
				swingingRight = true;
				swingTimer = 0f - swingTime;
			}
			float num2 = swingTimer / swingTime * swingAngle;
			base.transform.RotateAround(base.transform.position + base.transform.rotation * Vector3.down, Vector3.forward, num2 - base.transform.rotation.eulerAngles.z);
		}
	}
}
