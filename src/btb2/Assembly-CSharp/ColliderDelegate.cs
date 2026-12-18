using UnityEngine;

public class ColliderDelegate : MonoBehaviour
{
	public delegate void OnTriggerDelegate(Collider collider);

	public delegate void OnCollisionDelegate(Collision collision);

	public OnTriggerDelegate onTriggerEnter;

	public OnTriggerDelegate onTriggerStay;

	public OnTriggerDelegate onTriggerExit;

	public OnCollisionDelegate onCollisionEnter;

	public OnCollisionDelegate onCollisionStay;

	public OnCollisionDelegate onCollisionExit;

	private void OnTriggerEnter(Collider collider)
	{
		if (onTriggerEnter != null)
		{
			onTriggerEnter(collider);
		}
	}

	private void OnTriggerStay(Collider collider)
	{
		if (onTriggerStay != null)
		{
			onTriggerStay(collider);
		}
	}

	private void OnTriggerExit(Collider collider)
	{
		if (onTriggerExit != null)
		{
			onTriggerExit(collider);
		}
	}

	private void OnCollisionEnter(Collision collision)
	{
		if (onCollisionEnter != null)
		{
			onCollisionEnter(collision);
		}
	}

	private void OnCollisionStay(Collision collision)
	{
		if (onCollisionStay != null)
		{
			onCollisionStay(collision);
		}
	}

	private void OnCollisionExit(Collision collision)
	{
		if (onCollisionExit != null)
		{
			onCollisionExit(collision);
		}
	}
}
