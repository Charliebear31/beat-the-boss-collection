using UnityEngine;

public class MeteorCustomizationIconScript : MonoBehaviour
{
	public float spinSpeed = 15f;

	private void Start()
	{
		GetComponent<Rigidbody>().angularVelocity = Vector3.back * spinSpeed;
	}
}
