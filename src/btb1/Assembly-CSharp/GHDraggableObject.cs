using System.Collections;
using UnityEngine;

public class GHDraggableObject : MonoBehaviour
{
	public bool isDraggable = true;

	public bool isBeingDragged;

	private SpringJoint springJoint;

	private GameObject dragger;

	public GameObject draggedObject;

	public float SPRING_MULTIPLIER = 3000f;

	public bool attachToCenterOfMass;

	public float MAX_FORCE = 1000f;

	public bool canFlick;

	protected Vector3 beginPosition;

	protected bool flickExpired;

	protected float MAX_FLICK_TIME = 0.5f;

	public Collider colliderToDisable;

	public virtual void touchBegan(Vector3 iPosition)
	{
		if (draggedObject == null)
		{
			draggedObject = base.gameObject;
		}
		Vector3 position = draggedObject.transform.position;
		position.z = draggedObject.transform.position.z;
		if (!springJoint)
		{
			dragger = new GameObject("Rigidbody dragger");
			GHDraggerScript gHDraggerScript = dragger.AddComponent("GHDraggerScript") as GHDraggerScript;
			gHDraggerScript.draggedObject = base.gameObject.GetComponent<GHDraggableObject>();
			BoxCollider boxCollider = dragger.AddComponent("BoxCollider") as BoxCollider;
			float num = 0.001f;
			boxCollider.size = new Vector3(num, num, num);
			boxCollider.isTrigger = true;
			dragger.transform.position = position;
			dragger.layer = 4;
			Rigidbody rigidbody = dragger.AddComponent("Rigidbody") as Rigidbody;
			springJoint = dragger.AddComponent("SpringJoint") as SpringJoint;
			rigidbody.isKinematic = true;
		}
		if (attachToCenterOfMass)
		{
			Vector3 position2 = draggedObject.transform.TransformDirection(draggedObject.rigidbody.centerOfMass) + draggedObject.transform.position;
			position2 = springJoint.transform.InverseTransformPoint(position2);
			springJoint.anchor = position2;
		}
		else
		{
			Vector3 position3 = draggedObject.transform.TransformDirection(draggedObject.rigidbody.centerOfMass) + draggedObject.transform.position;
			position3 = springJoint.transform.InverseTransformPoint(position3);
			springJoint.anchor = position3;
		}
		springJoint.spring = SPRING_MULTIPLIER * draggedObject.rigidbody.mass;
		springJoint.damper = 0f;
		springJoint.maxDistance = 0f;
		springJoint.connectedBody = draggedObject.rigidbody;
		draggedObject.GetComponent<GHDraggableObject>().isBeingDragged = true;
		if (canFlick)
		{
			flickExpired = false;
			beginPosition = iPosition;
			StopCoroutine("startCountingFlickExpiration");
			StartCoroutine("startCountingFlickExpiration");
		}
		if (colliderToDisable != null)
		{
			colliderToDisable.enabled = false;
		}
	}

	private IEnumerator startCountingFlickExpiration()
	{
		yield return new WaitForSeconds(MAX_FLICK_TIME);
		flickExpired = true;
	}

	public virtual void touchMoved(Vector3 iPosition)
	{
		Vector3 position = Camera.main.ScreenToWorldPoint(iPosition);
		position.z = draggedObject.transform.position.z;
		if (dragger != null)
		{
			dragger.transform.position = position;
		}
	}

	public virtual void touchEnded(Vector3 iPosition, bool iCanFlick)
	{
		if (canFlick && iCanFlick && !flickExpired)
		{
			Debug.Log("Performing Flick");
			Vector3 vector = iPosition - beginPosition;
			float num = 30f;
			float num2 = num * vector.x;
			float num3 = num * vector.y;
			if (num2 > MAX_FORCE)
			{
				num2 = MAX_FORCE;
			}
			if (num3 > MAX_FORCE)
			{
				num3 = MAX_FORCE;
			}
			draggedObject.rigidbody.AddForce(new Vector3(num2 * draggedObject.rigidbody.mass, num3 * draggedObject.rigidbody.mass, 0f));
		}
		if (colliderToDisable != null)
		{
			colliderToDisable.enabled = true;
		}
		destryoDragger();
	}

	public virtual void touchEnded(Vector3 iPosition)
	{
		touchEnded(iPosition, iCanFlick: false);
	}

	public virtual void destryoDragger()
	{
		if (draggedObject != null)
		{
			draggedObject.GetComponent<GHDraggableObject>().isBeingDragged = false;
		}
		Object.Destroy(dragger);
	}

	protected virtual void Start()
	{
		if (draggedObject == null)
		{
			draggedObject = base.gameObject;
		}
	}

	protected virtual void Update()
	{
	}

	private void OnDestroy()
	{
		if (dragger != null)
		{
			Object.Destroy(dragger);
		}
	}
}
