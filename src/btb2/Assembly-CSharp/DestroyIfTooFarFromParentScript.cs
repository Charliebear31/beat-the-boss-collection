using System;
using System.Collections;
using UnityEngine;

public class DestroyIfTooFarFromParentScript : MonoBehaviour
{
	public delegate void DestroyIfTooFarDelegate();

	protected Collider parentCollider;

	public DestroyIfTooFarDelegate destroyIfTooFarDelegate;

	public float overlapRadius = 0.1f;

	public float checkInTime = 0.2f;

	private bool destroyAutomatically = true;

	private DestroyIfTooFarDelegate destroyIfTooFarHandler;

	public void InitScript(Collider iParentCollider, DestroyIfTooFarDelegate iDestroyIfTooFarHandler, bool iDestroyAutomatically, float iOverlapRadius)
	{
		destroyIfTooFarHandler = iDestroyIfTooFarHandler;
		destroyIfTooFarDelegate = (DestroyIfTooFarDelegate)Delegate.Combine(destroyIfTooFarDelegate, destroyIfTooFarHandler);
		parentCollider = iParentCollider;
		overlapRadius = iOverlapRadius;
		destroyAutomatically = iDestroyAutomatically;
		StartCoroutine(DestroyIfTooFarFromBossEnum());
	}

	public void InitScript(Collider iParentCollider, DestroyIfTooFarDelegate iDestroyIfTooFarHandler, bool iDestroyAutomatically)
	{
		InitScript(iParentCollider, iDestroyIfTooFarHandler, iDestroyAutomatically, overlapRadius);
	}

	private IEnumerator DestroyIfTooFarFromBossEnum()
	{
		yield return new WaitForSeconds(checkInTime);
		Collider[] colliders = Physics.OverlapSphere(base.transform.position, overlapRadius);
		bool needToDestroy = true;
		Collider[] array = colliders;
		foreach (Collider oneCollider in array)
		{
			if ((bool)oneCollider && oneCollider == parentCollider)
			{
				needToDestroy = false;
				break;
			}
		}
		if (needToDestroy)
		{
			if (destroyIfTooFarDelegate != null)
			{
				destroyIfTooFarDelegate();
			}
			if (destroyAutomatically)
			{
				UnityEngine.Object.Destroy(base.gameObject);
			}
		}
		else
		{
			UnityEngine.Object.Destroy(this);
		}
	}

	private void OnDestroy()
	{
		destroyIfTooFarDelegate = (DestroyIfTooFarDelegate)Delegate.Combine(destroyIfTooFarDelegate, destroyIfTooFarHandler);
	}
}
