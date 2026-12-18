using UnityEngine;

public class RussiaImpactSnow : MonoBehaviour
{
	public GameObject snowPSPrefab;

	public float velocityToTrigger = 5f;

	protected void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.GetComponent<Rigidbody>() != null && iCollider.GetComponent<Rigidbody>().velocity.sqrMagnitude >= velocityToTrigger * velocityToTrigger)
		{
			Vector3 zero = Vector3.zero;
			zero.x = iCollider.transform.position.x;
			zero.y = GetComponent<Collider>().bounds.center.y + GetComponent<Collider>().bounds.size.y / 2f - 0.1f;
			zero.z = base.transform.position.z + 0.2f;
			Object.Instantiate(snowPSPrefab, zero, Quaternion.identity);
		}
	}
}
