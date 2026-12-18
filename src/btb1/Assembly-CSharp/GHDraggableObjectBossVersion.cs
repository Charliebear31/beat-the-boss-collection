using UnityEngine;

public class GHDraggableObjectBossVersion : GHDraggableObject
{
	public Rigidbody flickRigidbody;

	private new void Start()
	{
	}

	private new void Update()
	{
	}

	public override void touchEnded(Vector3 iPosition)
	{
		if (canFlick && !flickExpired)
		{
			Vector3 vector = iPosition - beginPosition;
			float num = 30f;
			float num2 = num * vector.x;
			float num3 = num * vector.y;
			if (num2 > MAX_FORCE)
			{
				num2 = MAX_FORCE;
			}
			if (num3 > MAX_FORCE)
			{
				num3 = MAX_FORCE;
			}
			flickRigidbody.AddForce(new Vector3(num2 * flickRigidbody.mass, num3 * flickRigidbody.mass, 0f));
		}
		destryoDragger();
	}
}
