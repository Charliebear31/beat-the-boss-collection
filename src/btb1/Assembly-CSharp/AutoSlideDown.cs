using UnityEngine;

public class AutoSlideDown : MonoBehaviour
{
	public float slideAmount = 0.1f;

	private void Start()
	{
	}

	private void Update()
	{
		Vector3 position = base.gameObject.transform.position;
		base.gameObject.transform.position = new Vector3(position.x, position.y - slideAmount * Time.deltaTime, position.z);
	}
}
