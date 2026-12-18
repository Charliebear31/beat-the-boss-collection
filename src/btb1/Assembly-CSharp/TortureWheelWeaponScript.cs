using UnityEngine;

public class TortureWheelWeaponScript : WeaponScript
{
	public float timeUntilBossInChair = 0.1f;

	private float elapsedTimeBossHeldInChair;

	private bool bossInTriggerZone;

	private bool bossPrimedForAttach;

	private bool bossIsInChair;

	private bool bossReleased = true;

	private bool bossRemoved = true;

	public float[] releaseTimeByLevel = new float[3] { 20f, 20f, 20f };

	private float releaseTimer;

	protected override void Start()
	{
		base.Start();
		FixedJoint[] componentsInChildren = GetComponentsInChildren<FixedJoint>();
		FixedJoint[] array = componentsInChildren;
		foreach (FixedJoint fixedJoint in array)
		{
			if (fixedJoint.gameObject.name.Contains("Rope"))
			{
				fixedJoint.gameObject.GetComponent<tk2dSprite>().spriteId = fixedJoint.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("tortureWheelRope" + currentLevel);
				GameController.instance.ghTool.FadeTo(fixedJoint.gameObject, 0f, 0f);
				Vector3 position = fixedJoint.transform.position;
				position.z = -0.5f;
				fixedJoint.transform.position = position;
			}
		}
		tk2dSprite[] componentsInChildren2 = GetComponentsInChildren<tk2dSprite>();
		tk2dSprite[] array2 = componentsInChildren2;
		foreach (tk2dSprite tk2dSprite2 in array2)
		{
			if (tk2dSprite2.gameObject.name == "Bracket")
			{
				GameController.instance.ghTool.FadeTo(tk2dSprite2.gameObject, 0f, 0f);
			}
		}
		Vector3 position2 = base.transform.position;
		position2.z = -0.48f;
		base.transform.position = position2;
	}

	protected override void Update()
	{
		base.Update();
		bool flag = bossBody.GetComponent<GHDraggableObject>().isBeingDragged || bossHead.GetComponent<GHDraggableObject>().isBeingDragged;
		bossPrimedForAttach = flag && bossInTriggerZone && !bossIsInChair;
		if (!bossIsInChair && !flag)
		{
			bossRemoved = true;
			elapsedTimeBossHeldInChair = 0f;
		}
		if (bossIsInChair)
		{
			if (bossReleased && flag)
			{
				MonoBehaviour.print("Boss dragged from wheel");
				detachBoss();
			}
			if (!flag)
			{
				bossReleased = true;
			}
			releaseTimer += Time.deltaTime;
			if (releaseTimer >= releaseTimeByLevel[currentLevel])
			{
				detachBoss();
			}
		}
		else if (bossPrimedForAttach && bossInTriggerZone && (bossBody.GetComponent<GHDraggableObject>().isBeingDragged || bossHead.GetComponent<GHDraggableObject>().isBeingDragged))
		{
			elapsedTimeBossHeldInChair += Time.deltaTime;
			if (elapsedTimeBossHeldInChair > timeUntilBossInChair && bossRemoved)
			{
				MonoBehaviour.print("Boss being placed in torture wheel");
				bossReleased = false;
				bossRemoved = false;
				releaseTimer = 0f;
				attachBoss();
			}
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
			bossRemoved = true;
			elapsedTimeBossHeldInChair = 0f;
			MonoBehaviour.print("Dragged object has left the torture wheel trigger");
		}
		bossInTriggerZone = false;
	}

	public void attachBoss()
	{
		FixedJoint[] componentsInChildren = GetComponentsInChildren<FixedJoint>();
		FixedJoint[] array = componentsInChildren;
		foreach (FixedJoint fixedJoint in array)
		{
			if (fixedJoint.gameObject.name.Contains("Rope"))
			{
				fixedJoint.gameObject.GetComponent<tk2dSprite>().spriteId = fixedJoint.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("tortureWheelRope" + currentLevel);
			}
			if (fixedJoint.gameObject.name == "RopeLeftFoot")
			{
				Vector3 position = fixedJoint.transform.position;
				position.z = GameController.instance.currentBossRef.leftFoot.gameObject.transform.position.z;
				GameController.instance.currentBossRef.leftFoot.gameObject.transform.position = position;
				Quaternion quaternion = Quaternion.AngleAxis(90f, Vector3.forward);
				GameController.instance.currentBossRef.leftFoot.gameObject.transform.rotation = fixedJoint.transform.rotation * quaternion;
				GameController.instance.currentBossRef.leftFoot.gameObject.AddComponent(typeof(FixedJoint));
				GameController.instance.currentBossRef.leftFoot.gameObject.GetComponent<FixedJoint>().connectedBody = fixedJoint.rigidbody;
			}
			else if (fixedJoint.gameObject.name == "RopeRightFoot")
			{
				Quaternion quaternion2 = Quaternion.AngleAxis(90f, Vector3.forward);
				GameController.instance.currentBossRef.rightFoot.gameObject.transform.rotation = fixedJoint.transform.rotation * quaternion2;
				Vector3 position2 = fixedJoint.transform.position;
				position2.z = GameController.instance.currentBossRef.rightFoot.gameObject.transform.position.z;
				GameController.instance.currentBossRef.rightFoot.gameObject.transform.position = position2;
				GameController.instance.currentBossRef.rightFoot.gameObject.AddComponent(typeof(FixedJoint));
				GameController.instance.currentBossRef.rightFoot.gameObject.GetComponent<FixedJoint>().connectedBody = fixedJoint.rigidbody;
			}
			else if (fixedJoint.gameObject.name == "RopeLeftHand")
			{
				Vector3 position3 = fixedJoint.transform.position;
				position3.z = GameController.instance.currentBossRef.leftHand.gameObject.transform.position.z;
				GameController.instance.currentBossRef.leftHand.gameObject.transform.position = position3;
				GameController.instance.currentBossRef.leftHand.gameObject.transform.rotation = fixedJoint.transform.rotation;
				GameController.instance.currentBossRef.leftHand.gameObject.AddComponent(typeof(FixedJoint));
				GameController.instance.currentBossRef.leftHand.gameObject.GetComponent<FixedJoint>().connectedBody = fixedJoint.rigidbody;
			}
			else if (fixedJoint.gameObject.name == "RopeRightHand")
			{
				Vector3 position4 = fixedJoint.transform.position;
				position4.z = GameController.instance.currentBossRef.rightHand.gameObject.transform.position.z;
				GameController.instance.currentBossRef.rightHand.gameObject.transform.position = position4;
				GameController.instance.currentBossRef.rightHand.gameObject.transform.rotation = fixedJoint.transform.rotation;
				GameController.instance.currentBossRef.rightHand.gameObject.AddComponent(typeof(FixedJoint));
				GameController.instance.currentBossRef.rightHand.gameObject.GetComponent<FixedJoint>().connectedBody = fixedJoint.rigidbody;
			}
			GameController.instance.ghTool.FadeTo(fixedJoint.gameObject, 1f, 0f);
		}
		if (currentLevel == 2)
		{
			tk2dSprite[] componentsInChildren2 = GetComponentsInChildren<tk2dSprite>();
			tk2dSprite[] array2 = componentsInChildren2;
			foreach (tk2dSprite tk2dSprite2 in array2)
			{
				if (tk2dSprite2.gameObject.name == "Bracket")
				{
					GameController.instance.ghTool.FadeTo(tk2dSprite2.gameObject, 1f, 0f);
				}
			}
		}
		bossIsInChair = true;
	}

	public void detachBoss()
	{
		FixedJoint[] componentsInChildren = GetComponentsInChildren<FixedJoint>();
		FixedJoint[] array = componentsInChildren;
		foreach (FixedJoint fixedJoint in array)
		{
			if (fixedJoint.gameObject.name.Contains("Rope"))
			{
				fixedJoint.gameObject.GetComponent<tk2dSprite>().spriteId = fixedJoint.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("tortureWheelRope" + currentLevel + "Broken");
				GameController.instance.ghTool.FadeTo(fixedJoint.gameObject, 0f, 1f);
			}
		}
		if (GameController.instance.currentBossRef.rightFoot != null)
		{
			Object.Destroy(GameController.instance.currentBossRef.rightFoot.gameObject.GetComponent<FixedJoint>());
		}
		if (GameController.instance.currentBossRef.rightHand != null)
		{
			Object.Destroy(GameController.instance.currentBossRef.rightHand.gameObject.GetComponent<FixedJoint>());
		}
		if (GameController.instance.currentBossRef.leftHand != null)
		{
			Object.Destroy(GameController.instance.currentBossRef.leftHand.gameObject.GetComponent<FixedJoint>());
		}
		if (GameController.instance.currentBossRef.leftFoot != null)
		{
			Object.Destroy(GameController.instance.currentBossRef.leftFoot.gameObject.GetComponent<FixedJoint>());
		}
		if (currentLevel == 2)
		{
			tk2dSprite[] componentsInChildren2 = GetComponentsInChildren<tk2dSprite>();
			tk2dSprite[] array2 = componentsInChildren2;
			foreach (tk2dSprite tk2dSprite2 in array2)
			{
				if (tk2dSprite2.gameObject.name == "Bracket")
				{
					GameController.instance.ghTool.FadeTo(tk2dSprite2.gameObject, 0f, 0f);
				}
			}
		}
		bossIsInChair = false;
	}

	protected void OnDestroy()
	{
		detachBoss();
	}
}
