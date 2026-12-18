using UnityEngine;

public class RopeNoRotationScript : MonoBehaviour
{
	private void Start()
	{
	}

	private void Update()
	{
	}

	private void FixedUpdate()
	{
		Vector3 eulerAngles = base.transform.eulerAngles;
		eulerAngles.x = 0f;
		eulerAngles.y = 0f;
		Vector3 localPosition = base.transform.localPosition;
		localPosition.z = 0f;
		base.transform.localPosition = localPosition;
		base.transform.eulerAngles = eulerAngles;
	}
}
