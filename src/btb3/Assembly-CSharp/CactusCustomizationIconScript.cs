using UnityEngine;

public class CactusCustomizationIconScript : MonoBehaviour
{
	public GameObject cactusArmLeft;

	public GameObject cactusArmRight;

	public GameObject cactusHead;

	public Transform leftArmAnchor;

	public Transform rightArmAnchor;

	public Transform headAnchor;

	public float swingAngle = 15f;

	public float swingTime = 0.4f;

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
		}
		else
		{
			swingTimer -= Time.deltaTime;
			if (swingTimer <= 0f - swingTime)
			{
				swingingRight = true;
				swingTimer = 0f - swingTime;
			}
		}
		float num = swingTimer / swingTime * swingAngle;
		if (cactusHead != null && headAnchor != null)
		{
			cactusHead.transform.RotateAround(headAnchor.position, Vector3.forward, num - cactusHead.transform.rotation.eulerAngles.z);
		}
		if (cactusArmLeft != null && leftArmAnchor != null)
		{
			cactusArmLeft.transform.RotateAround(leftArmAnchor.position, Vector3.forward, 0f - num - cactusArmLeft.transform.rotation.eulerAngles.z);
		}
		if (cactusArmRight != null && rightArmAnchor != null)
		{
			cactusArmRight.transform.RotateAround(rightArmAnchor.position, Vector3.forward, 0f - num - cactusArmRight.transform.rotation.eulerAngles.z);
		}
	}
}
