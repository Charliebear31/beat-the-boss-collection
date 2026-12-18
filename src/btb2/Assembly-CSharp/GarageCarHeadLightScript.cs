using UnityEngine;

public class GarageCarHeadLightScript : DetonatableObjectScript
{
	public override void DetonateNow()
	{
		if (base.rigidbody.velocity.x > 0f)
		{
			base.rigidbody.AddForce(100f, 0f, 0f, ForceMode.Acceleration);
		}
		else
		{
			base.rigidbody.AddForce(-100f, 0f, 0f, ForceMode.Acceleration);
		}
	}
}
