using System;
using UnityEngine;

public class ColliderCallbackScript : MonoBehaviour
{
	public Action<Collision> OnCollisionEnterCallback;

	public Action<Collision> OnCollisionStayCallback;

	public Action<Collision> OnCollisionExitCallback;

	public Action<Collider> OnTriggerEnterCallback;

	public Action<Collider> OnTriggerStayCallback;

	public Action<Collider> OnTriggerExitCallback;

	protected void OnCollisionEnter(Collision iCollision)
	{
		if (OnCollisionEnterCallback != null)
		{
			OnCollisionEnterCallback(iCollision);
		}
	}

	protected void OnCollisionStay(Collision iCollision)
	{
		if (OnCollisionStayCallback != null)
		{
			OnCollisionStayCallback(iCollision);
		}
	}

	protected void OnCollisionExit(Collision iCollision)
	{
		if (OnCollisionExitCallback != null)
		{
			OnCollisionExitCallback(iCollision);
		}
	}

	protected void OnTriggerEnter(Collider iCollider)
	{
		Debug.Log("Collision");
		if (OnTriggerEnterCallback != null)
		{
			OnTriggerEnterCallback(iCollider);
		}
	}

	protected void OnTriggerStay(Collider iCollider)
	{
		if (OnTriggerStayCallback != null)
		{
			OnTriggerStayCallback(iCollider);
		}
	}

	protected void OnTriggerExit(Collider iCollider)
	{
		if (OnTriggerExitCallback != null)
		{
			OnTriggerExitCallback(iCollider);
		}
	}
}
