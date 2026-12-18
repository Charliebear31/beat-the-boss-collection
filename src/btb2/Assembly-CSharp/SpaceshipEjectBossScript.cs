using System.Collections;
using UnityEngine;

public class SpaceshipEjectBossScript : MonoBehaviour
{
	protected Vector3[] leftPositions = new Vector3[3]
	{
		new Vector3(-1.25f, 1.146f, 3f),
		new Vector3(-1.25f, 0.281f, 3f),
		new Vector3(-1.25f, -0.478f, 3f)
	};

	protected Vector3[] rightPositions = new Vector3[3]
	{
		new Vector3(1.588f, -0.337f, 3f),
		new Vector3(1.588f, 0.478f, 3f),
		new Vector3(1.588f, 1.23f, 3f)
	};

	protected bool isOnLeftSide;

	protected bool alreadyRemovedDelegate;

	protected Transform head;

	protected Transform body;

	protected Transform leftFoot;

	protected Transform rightFoot;

	protected Transform leftHand;

	protected Transform rightHand;

	protected void Start()
	{
		if (Random.Range(0, 2) == 1)
		{
			isOnLeftSide = true;
		}
		Vector3 position = PlayScene.instance.GetCurrentStage().transform.position;
		for (int i = 0; i < 3; i++)
		{
			rightPositions[i] += position;
			leftPositions[i] += position;
		}
		StartCoroutine(startAnimation());
		StartCoroutine(destroyIfOutOfBounds());
	}

	private IEnumerator startAnimation()
	{
		head = base.gameObject.transform.Find("head");
		body = base.gameObject.transform.Find("body");
		leftFoot = base.gameObject.transform.Find("leftFoot");
		rightFoot = base.gameObject.transform.Find("rightFoot");
		leftHand = base.gameObject.transform.Find("leftHand");
		rightHand = base.gameObject.transform.Find("rightHand");
		if (head == null || body == null || leftFoot == null || rightFoot == null || leftHand == null || rightHand == null)
		{
			yield break;
		}
		for (int i = 0; i < Random.Range(1, 4); i++)
		{
			int index = Random.Range(0, 3);
			Vector3 startPos;
			Vector3 endPos;
			if (isOnLeftSide)
			{
				startPos = leftPositions[index];
				endPos = rightPositions[index];
				isOnLeftSide = false;
			}
			else
			{
				startPos = rightPositions[index];
				endPos = leftPositions[index];
				isOnLeftSide = true;
			}
			MoveBossTo(startPos);
			body.rigidbody.isKinematic = true;
			yield return new WaitForSeconds(1f);
			body.rigidbody.isKinematic = false;
			Vector3 forceDirection = (endPos - startPos) * 0.25f;
			body.rigidbody.velocity = forceDirection;
			body.rigidbody.angularVelocity = Vector3.forward * Random.Range(-100f, 100f);
			yield return new WaitForSeconds(Random.Range(40f, 60f));
		}
		Object.Destroy(base.gameObject);
		yield return null;
	}

	protected void MoveBossTo(Vector3 pos)
	{
		Vector3 position = pos;
		position.z += head.transform.position.z - body.transform.position.z;
		head.transform.position = position;
		position = pos;
		position.z += leftFoot.transform.position.z - body.transform.position.z;
		leftFoot.transform.position = position;
		position = pos;
		position.z += rightFoot.transform.position.z - body.transform.position.z;
		rightFoot.transform.position = position;
		position = pos;
		position.z += leftHand.transform.position.z - body.transform.position.z;
		leftHand.transform.position = position;
		position = pos;
		position.z += rightHand.transform.position.z - body.transform.position.z;
		rightHand.transform.position = position;
		body.transform.position = pos;
	}

	private IEnumerator destroyIfOutOfBounds()
	{
		while (base.gameObject.activeSelf)
		{
			if ((body != null && Mathf.Abs(body.position.x) > 5f) || Mathf.Abs(body.position.y) > 5f)
			{
				Object.Destroy(base.gameObject);
			}
			yield return new WaitForSeconds(2f);
		}
	}
}
