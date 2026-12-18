using UnityEngine;

public class Coin3dScript : MonoBehaviour
{
	public float speed = 3f;

	private void Start()
	{
	}

	private void Update()
	{
		Quaternion identity = Quaternion.identity;
		Vector3 eulerAngles = base.transform.rotation.eulerAngles;
		eulerAngles.y += speed;
		identity.eulerAngles = eulerAngles;
		base.transform.localRotation = identity;
	}
}
