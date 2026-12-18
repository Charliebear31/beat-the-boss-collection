using UnityEngine;

public class PushTrigger : MonoBehaviour
{
	public Vector3 pushDirection = Vector3.down;

	public float pushForce = 500f;

	private void OnTriggerStay(Collider iCollider)
	{
		if (iCollider.GetComponent<Rigidbody>() != null)
		{
			iCollider.GetComponent<Rigidbody>().AddForce(Time.deltaTime * pushForce * pushDirection, ForceMode.Acceleration);
		}
	}
}
