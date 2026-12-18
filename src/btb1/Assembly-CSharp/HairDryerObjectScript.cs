using UnityEngine;

public class HairDryerObjectScript : MonoBehaviour
{
	public GameObject bulletPrefab;

	protected BodyPart bossBody;

	protected BodyPart bossHead;

	private bool onRight;

	private float countdownToFire;

	protected void Start()
	{
	}

	protected virtual void Awake()
	{
	}

	protected virtual void Update()
	{
		if (GetComponent<GHDraggableObject>().isBeingDragged)
		{
			base.rigidbody.isKinematic = false;
			rotateTowardsBoss();
		}
		else
		{
			base.rigidbody.isKinematic = true;
		}
	}

	protected void rotateTowardsBoss()
	{
		if (GameController.instance != null && GameController.instance.currentBossRef != null)
		{
			bossHead = GameController.instance.currentBossRef.head;
			bossBody = GameController.instance.currentBossRef.body;
		}
		if (bossHead != null)
		{
			if (base.transform.position.x >= bossHead.transform.position.x && !onRight)
			{
				Vector3 scale = new Vector3(0f - GetComponent<tk2dSprite>().scale.x, GetComponent<tk2dSprite>().scale.y, GetComponent<tk2dSprite>().scale.z);
				GetComponent<tk2dSprite>().scale = scale;
				onRight = true;
			}
			else if (base.transform.position.x < bossHead.transform.position.x && onRight)
			{
				Vector3 scale2 = new Vector3(0f - GetComponent<tk2dSprite>().scale.x, GetComponent<tk2dSprite>().scale.y, GetComponent<tk2dSprite>().scale.z);
				GetComponent<tk2dSprite>().scale = scale2;
				onRight = false;
			}
			Vector3 vector = (bossHead.transform.position - bossBody.transform.position) * 0.5f + bossBody.transform.position;
			Vector3 vector2 = vector - base.transform.position;
			if (vector2.sqrMagnitude > 1f)
			{
				Quaternion rotation = Quaternion.LookRotation(-vector2, new Vector3(0f, 0f, -1f));
				rotation.x = 0f;
				rotation.y = 0f;
				base.transform.rotation = rotation;
			}
		}
	}
}
