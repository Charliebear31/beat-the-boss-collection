using System.Collections;
using UnityEngine;

public class GHDraggerScript : MonoBehaviour
{
	private bool ifOutSideKillImmediately;

	public GHDraggableObject draggedObject;

	private bool isOutSide;

	private void Start()
	{
	}

	private void Update()
	{
	}

	private void OnTriggerExit(Collider iCollider)
	{
		if (iCollider.name.Equals("BoxSize"))
		{
			if (ifOutSideKillImmediately)
			{
				draggedObject.touchEnded(draggedObject.transform.position);
				return;
			}
			isOutSide = true;
			StopCoroutine("DestroyIfOutsideForTooLong");
			StartCoroutine("DestroyIfOutsideForTooLong");
		}
	}

	private IEnumerator DestroyIfOutsideForTooLong()
	{
		yield return new WaitForSeconds(0.2f);
		if (isOutSide)
		{
			draggedObject.touchEnded(base.transform.position, iCanFlick: false);
		}
	}

	protected virtual void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.name.Equals("BoxSize"))
		{
			isOutSide = false;
		}
	}
}
