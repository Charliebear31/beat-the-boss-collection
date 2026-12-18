using UnityEngine;

public class FlyingBirdWeaponScript : WeaponScript
{
	public float rotationSpeed = 100f;

	public GameObject birdHead;

	public GameObject birdBody;

	public float newDestroyTime = 10f;

	public AudioClip[] birdBreakSounds;

	public bool birdSwiped;

	protected float objectiveHeight = 2.5f;

	protected bool overCamera;

	protected override void Start()
	{
		base.Start();
		float orthographicSize = PlayScene.instance.mainCamera.orthographicSize;
		CapsuleCollider component = base.gameObject.GetComponent<CapsuleCollider>();
		float num = component.height / 2f;
		objectiveHeight = orthographicSize + num;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (birdSwiped)
		{
			base.OnCollisionEnter(iCollision);
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && overCamera)
			{
				completeObjective();
			}
		}
	}

	protected override void Update()
	{
		rotateBird();
		if (!overCamera && theTransform.position.y > objectiveHeight)
		{
			overCamera = true;
		}
		base.Update();
	}

	protected virtual void rotateBird()
	{
		Vector3 vector = base.gameObject.GetComponent<Rigidbody>().velocity.normalized * -1f;
		if (vector != Vector3.zero)
		{
			Quaternion b = Quaternion.LookRotation(vector, new Vector3(0f, 0f, 1f));
			b.x = 0f;
			b.y = 0f;
			base.gameObject.transform.rotation = Quaternion.Slerp(base.gameObject.transform.rotation, b, Time.deltaTime * rotationSpeed);
		}
	}

	protected virtual void completeObjective()
	{
		Debug.Log("Complete Objective");
		ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia27, 1);
		if (birdBody != null)
		{
			birdBody.transform.parent = null;
			CapsuleCollider component = birdBody.GetComponent<CapsuleCollider>();
			component.enabled = true;
			Rigidbody component2 = birdBody.GetComponent<Rigidbody>();
			if (component2 != null)
			{
				component2.isKinematic = false;
			}
			destroyThisTimed destroyThisTimed2 = birdBody.AddComponent<destroyThisTimed>();
			destroyThisTimed2.destroyTime = newDestroyTime;
			SoundManager.instance.PlaySound(birdBreakSounds, base.gameObject.transform.position);
		}
		if (birdHead != null)
		{
			birdHead.transform.parent = null;
			CapsuleCollider component3 = birdHead.GetComponent<CapsuleCollider>();
			component3.enabled = true;
			Rigidbody component4 = birdHead.GetComponent<Rigidbody>();
			if (component4 != null)
			{
				component4.isKinematic = false;
			}
			destroyThisTimed destroyThisTimed3 = birdHead.AddComponent<destroyThisTimed>();
			destroyThisTimed3.destroyTime = newDestroyTime;
		}
		Object.Destroy(base.gameObject);
	}
}
