using UnityEngine;

public class GHDraggableNoPhysics : GHDraggableObject
{
	public override void touchBegan(Vector3 iPosition)
	{
		if (draggedObject == null)
		{
			draggedObject = base.gameObject;
		}
		Vector3 position = draggedObject.transform.position;
		position.z = draggedObject.transform.position.z;
		if (draggedObject != null)
		{
			draggedObject.GetComponent<GHDraggableObject>().isBeingDragged = true;
		}
	}

	public override void touchMoved(Vector3 iPosition)
	{
		Vector3 position = Camera.main.ScreenToWorldPoint(iPosition);
		position.z = draggedObject.transform.position.z;
		if (draggedObject != null)
		{
			draggedObject.transform.position = position;
		}
	}

	public override void destryoDragger()
	{
		if (draggedObject != null)
		{
			draggedObject.GetComponent<GHDraggableObject>().isBeingDragged = false;
		}
	}
}
