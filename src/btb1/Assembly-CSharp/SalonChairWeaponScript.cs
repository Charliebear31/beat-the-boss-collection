using UnityEngine;

public class SalonChairWeaponScript : WeaponScript
{
	public bool isActive;

	public Vector3 positionOffset = Vector3.zero;

	private Vector3 initialPosition;

	public bool inPosition;

	public float timeUntilBossInChair = 0.1f;

	private float elapsedTimeBossHeldInChair;

	private bool bossInTriggerZone;

	private bool bossIsInChair;

	public Vector3 bossHeadPositionOffset = Vector3.zero;

	public Vector3 bossBodyPositionOffset = Vector3.zero;

	private bool isHairAnimating;

	private bool bossReleased = true;

	private bool chairReleased = true;

	protected override void Start()
	{
		if (base.transform.parent == null)
		{
			initialPosition = base.transform.position;
		}
		else
		{
			initialPosition = base.transform.localPosition;
		}
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
		if (!GetComponent<GHDraggableObject>().isBeingDragged)
		{
			chairReleased = true;
		}
		if (isActive)
		{
			if (!inPosition)
			{
				if ((base.transform.localPosition - (initialPosition + positionOffset)).sqrMagnitude < 0.25f)
				{
					inPosition = true;
					GetComponent<BoxCollider>().isTrigger = true;
					Vector3 center = GetComponent<BoxCollider>().center;
					center.x = 0f;
					GetComponent<BoxCollider>().center = center;
					Vector3 size = GetComponent<BoxCollider>().size;
					size.z = 1f;
					GetComponent<BoxCollider>().size = size;
				}
			}
			else if (isHairAnimating)
			{
				if (!GetComponentInChildren<salonChairTopScript>().isTopAnimating())
				{
					isHairAnimating = false;
					GetComponentInChildren<salonChairTopScript>().gameObject.GetComponent<GHDraggableObject>().isDraggable = true;
				}
			}
			else if (bossIsInChair)
			{
				if (bossReleased && (bossBody.GetComponent<GHDraggableObject>().isBeingDragged || bossHead.GetComponent<GHDraggableObject>().isBeingDragged))
				{
					MonoBehaviour.print("Boss dragged from chair");
					detachBoss();
					GetComponentInChildren<salonChairTopScript>().setTopPartZ(infront: false);
				}
				if (!bossBody.GetComponent<GHDraggableObject>().isBeingDragged && !bossHead.GetComponent<GHDraggableObject>().isBeingDragged)
				{
					bossReleased = true;
				}
				if (GetComponentInChildren<salonChairTopScript>().gameObject.GetComponent<GHDraggableObject>().isBeingDragged)
				{
					MonoBehaviour.print("Chair Top Clicked, start animation");
					lockFeet();
					isHairAnimating = true;
					GetComponentInChildren<salonChairTopScript>().gameObject.GetComponent<GHDraggableObject>().isDraggable = false;
					GetComponentInChildren<salonChairTopScript>().startAnimation(bossHead);
					GHUtility.PlaySound(explosionSounds[0]);
				}
			}
			else if (bossInTriggerZone && (bossBody.GetComponent<GHDraggableObject>().isBeingDragged || bossHead.GetComponent<GHDraggableObject>().isBeingDragged))
			{
				elapsedTimeBossHeldInChair += Time.deltaTime;
				if (elapsedTimeBossHeldInChair > timeUntilBossInChair)
				{
					MonoBehaviour.print("Boss being placed in chair");
					bossReleased = false;
					bossIsInChair = true;
					Vector3 position = base.transform.position + bossBodyPositionOffset;
					position.z = bossBody.transform.position.z;
					bossBody.transform.position = position;
					bossBody.transform.localRotation = Quaternion.identity;
					bossBody.rigidbody.isKinematic = true;
					lockFeet();
					GetComponentInChildren<salonChairTopScript>().setTopPartZ(infront: true);
				}
			}
			else if (chairReleased && GetComponent<GHDraggableObject>().isBeingDragged)
			{
				MonoBehaviour.print("deactivate salon chair");
				detachBoss();
				isActive = false;
				inPosition = false;
				chairReleased = false;
				GetComponent<BoxCollider>().isTrigger = false;
				GHUtility.MoveTo(base.gameObject, initialPosition, 0.4f);
				playSwingSound();
			}
		}
		else if (inPosition)
		{
			if (chairReleased && GetComponent<GHDraggableObject>().isBeingDragged)
			{
				MonoBehaviour.print("activate salon chair");
				inPosition = false;
				isActive = true;
				chairReleased = false;
				GetComponent<BoxCollider>().isTrigger = false;
				if (base.transform.parent == null)
				{
					GHUtility.MoveTo(base.gameObject, base.transform.position + positionOffset, 0.4f);
				}
				else
				{
					GHUtility.MoveTo(base.gameObject, initialPosition + positionOffset, 0.4f);
				}
				playSwingSound();
			}
		}
		else if ((base.transform.localPosition - initialPosition).sqrMagnitude < 0.25f)
		{
			inPosition = true;
			GetComponent<BoxCollider>().isTrigger = true;
			Vector3 center2 = GetComponent<BoxCollider>().center;
			center2.x = -0.3f;
			GetComponent<BoxCollider>().center = center2;
			Vector3 size2 = GetComponent<BoxCollider>().size;
			size2.z = 14f;
			GetComponent<BoxCollider>().size = size2;
		}
	}

	private void lockFeet()
	{
		Vector3 vector = Vector3.one * 0.3f;
		vector.x *= 0.75f;
		GameController.instance.currentBossRef.leftFoot.transform.position = bossBody.transform.position - vector;
		GameController.instance.currentBossRef.leftFoot.transform.rotation = Quaternion.identity;
		GameController.instance.currentBossRef.leftFoot.rigidbody.isKinematic = true;
		vector.y *= -1f;
		vector.z *= -1f;
		GameController.instance.currentBossRef.rightFoot.transform.position = bossBody.transform.position + vector;
		GameController.instance.currentBossRef.rightFoot.transform.rotation = Quaternion.identity;
		GameController.instance.currentBossRef.rightFoot.rigidbody.isKinematic = true;
	}

	public void playSwingSound()
	{
		GHUtility.PlaySound(creationSounds[0]);
	}

	public void detachBoss()
	{
		bossIsInChair = false;
		elapsedTimeBossHeldInChair = 0f;
		if (bossHead != null)
		{
			bossHead.rigidbody.isKinematic = false;
		}
		if (bossBody != null)
		{
			bossBody.rigidbody.isKinematic = false;
		}
		if (GameController.instance.currentBossRef.rightFoot != null)
		{
			Vector3 position = GameController.instance.currentBossRef.rightFoot.transform.position;
			position.z = -0.49f;
			GameController.instance.currentBossRef.rightFoot.transform.position = position;
			GameController.instance.currentBossRef.rightFoot.rigidbody.isKinematic = false;
		}
		if (GameController.instance.currentBossRef.leftFoot != null)
		{
			Vector3 position = GameController.instance.currentBossRef.leftFoot.transform.position;
			position.z = -0.49f;
			GameController.instance.currentBossRef.leftFoot.transform.position = position;
			GameController.instance.currentBossRef.leftFoot.rigidbody.isKinematic = false;
		}
	}

	protected void OnTriggerEnter(Collider icollider)
	{
		bossInTriggerZone = true;
	}

	protected void OnTriggerExit(Collider iCollider)
	{
		if (iCollider.GetComponent<GHDraggableObject>() != null && iCollider.GetComponent<GHDraggableObject>().isBeingDragged)
		{
			bossInTriggerZone = false;
			elapsedTimeBossHeldInChair = 0f;
		}
	}

	protected void OnDestroy()
	{
		detachBoss();
	}
}
