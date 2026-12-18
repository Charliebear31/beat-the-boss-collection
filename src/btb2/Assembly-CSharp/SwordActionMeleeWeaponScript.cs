using UnityEngine;

public class SwordActionMeleeWeaponScript : MeleeWeaponScript
{
	protected bool IsBeingDragged;

	protected float lastX;

	protected float velocity;

	protected float MAX_ANGLE = 90f;

	public float MIN_VELOCITY_TO_FLIP = 4f;

	public bool useRotationAction = true;

	protected override void Update()
	{
		base.Update();
		if (dragger == null)
		{
			MonoBehaviour.print("The Dragger is Null");
		}
		if (dragScript == null)
		{
			MonoBehaviour.print("The DragScript is Null");
		}
		if (IsBeingDragged)
		{
			if (dragScript.isBeingDragged)
			{
				OnDragMoved();
			}
			else
			{
				OnDragEnd();
			}
		}
		else if (dragScript.isBeingDragged)
		{
			OnDragBegin();
		}
	}

	protected virtual void OnDragBegin()
	{
		IsBeingDragged = true;
		base.rigidbody.constraints = (RigidbodyConstraints)120;
		GHTool.RotateTo(base.gameObject, Vector3.zero, 0.5f);
	}

	protected virtual void OnDragMoved()
	{
		if (useRotationAction)
		{
			float f = (velocity = (lastX - base.transform.position.x) / Time.deltaTime);
			if (velocity > MAX_ANGLE)
			{
				velocity = MAX_ANGLE;
			}
			else if (velocity < 0f - MAX_ANGLE)
			{
				velocity = 0f - MAX_ANGLE;
			}
			if (Mathf.Abs(f) > MIN_VELOCITY_TO_FLIP)
			{
				lastX = base.transform.position.x;
				base.transform.Rotate(new Vector3(0f, 0f, 1f), velocity);
			}
		}
	}

	protected virtual void OnDragEnd()
	{
		IsBeingDragged = false;
		base.rigidbody.constraints = (RigidbodyConstraints)56;
		if (!useRotationAction)
		{
			base.rigidbody.AddTorque(Vector3.forward * 25f);
		}
	}
}
