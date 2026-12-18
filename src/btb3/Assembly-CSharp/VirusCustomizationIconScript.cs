using UnityEngine;

public class VirusCustomizationIconScript : MonoBehaviour
{
	public float wanderRadius = 0.6f;

	public float wanderSpeed = 0.5f;

	public float rotateSpeed = 10f;

	private void FixedUpdate()
	{
		Vector3 vector = Random.insideUnitCircle.normalized * wanderRadius;
		Vector3 b = (vector - base.transform.localPosition).normalized * wanderSpeed;
		GetComponent<Rigidbody>().velocity = Vector3.Slerp(GetComponent<Rigidbody>().velocity, b, Time.deltaTime * rotateSpeed);
	}
}
