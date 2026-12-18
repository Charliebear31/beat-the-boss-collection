using System.Collections;
using UnityEngine;

public class DraggableObject : MonoBehaviour
{
	public delegate void DraggingObjectDelegate(bool iIsBeingDragged);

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

	public DraggingObjectDelegate draggingObjectDelegate;

	public bool animateEmmiters;

	public bool turnEmmiterOn;

	public GameObject[] emmiters;

	public bool animateAudio;

	public bool turnAudioOn;

	public GameObject[] audioGameObjects;

	protected float resetTouchTime = 300f;

	protected float resetTouchTimer;

	protected virtual void Start()
	{
		if (draggedObject == null)
		{
			draggedObject = base.gameObject;
		}
		if (animateEmmiters)
		{
			for (int i = 0; i < emmiters.Length; i++)
			{
				GameObject gameObject = emmiters[i];
				ParticleEmitter component = gameObject.GetComponent<ParticleEmitter>();
				component.emit = !turnEmmiterOn;
			}
		}
		if (!animateAudio)
		{
			return;
		}
		for (int j = 0; j < audioGameObjects.Length; j++)
		{
			GameObject gameObject2 = audioGameObjects[j];
			AudioRepeatScript component2 = gameObject2.GetComponent<AudioRepeatScript>();
			if (turnAudioOn)
			{
				component2.StopLoop();
			}
		}
	}

	protected virtual void Update()
	{
		if (isBeingDragged)
		{
			resetTouchTimer += Time.deltaTime;
			if (resetTouchTimer > resetTouchTime)
			{
				touchEnded(Vector3.zero, iCanFlick: false);
				resetTouchTimer = 0f;
			}
		}
	}

	private void OnDestroy()
	{
		if (dragger != null)
		{
			Object.Destroy(dragger);
		}
	}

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
			BoxCollider boxCollider = dragger.AddComponent("BoxCollider") as BoxCollider;
			float num = 0.001f;
			boxCollider.size = new Vector3(num, num, num);
			boxCollider.isTrigger = true;
			dragger.transform.position = position;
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
		draggedObject.GetComponent<DraggableObject>().SetObjectBeingDragged(iIsBeingDragged: true);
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
		if (animateEmmiters)
		{
			for (int i = 0; i < emmiters.Length; i++)
			{
				GameObject gameObject = emmiters[i];
				ParticleEmitter component = gameObject.GetComponent<ParticleEmitter>();
				component.emit = turnEmmiterOn;
			}
		}
		if (animateAudio)
		{
			for (int j = 0; j < audioGameObjects.Length; j++)
			{
				GameObject gameObject2 = audioGameObjects[j];
				AudioRepeatScript component2 = gameObject2.GetComponent<AudioRepeatScript>();
				if (turnAudioOn)
				{
					component2.StartLoop();
				}
				else
				{
					component2.StopLoop();
				}
			}
		}
		resetTouchTimer = 0f;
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
		if (animateEmmiters)
		{
			for (int i = 0; i < emmiters.Length; i++)
			{
				GameObject gameObject = emmiters[i];
				ParticleEmitter component = gameObject.GetComponent<ParticleEmitter>();
				component.emit = !turnEmmiterOn;
			}
		}
		if (!animateAudio)
		{
			return;
		}
		for (int j = 0; j < audioGameObjects.Length; j++)
		{
			GameObject gameObject2 = audioGameObjects[j];
			AudioRepeatScript component2 = gameObject2.GetComponent<AudioRepeatScript>();
			if (!turnAudioOn)
			{
				component2.StartLoop();
			}
			else
			{
				component2.StopLoop();
			}
		}
	}

	public virtual void touchEnded(Vector3 iPosition)
	{
		touchEnded(iPosition, iCanFlick: false);
	}

	public virtual void destryoDragger()
	{
		if (draggedObject != null)
		{
			draggedObject.GetComponent<DraggableObject>().SetObjectBeingDragged(iIsBeingDragged: false);
		}
		Object.Destroy(dragger);
	}

	private void SetObjectBeingDragged(bool iIsBeingDragged)
	{
		isBeingDragged = iIsBeingDragged;
		if (draggingObjectDelegate != null)
		{
			draggingObjectDelegate(iIsBeingDragged);
		}
	}

	private IEnumerator startCountingFlickExpiration()
	{
		yield return new WaitForSeconds(MAX_FLICK_TIME);
		flickExpired = true;
	}
}
