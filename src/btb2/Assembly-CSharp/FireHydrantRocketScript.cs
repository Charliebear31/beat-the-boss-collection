using System;
using System.Collections;
using UnityEngine;

public class FireHydrantRocketScript : MonoBehaviour
{
	public GameObject rocketForce;

	private void Start()
	{
		AutoDestroyObject component = base.gameObject.GetComponent<AutoDestroyObject>();
		component.destroyObjectCall = (AutoDestroyObject.DestroyObjectCall)Delegate.Combine(component.destroyObjectCall, new AutoDestroyObject.DestroyObjectCall(destroyObjectCallHandler));
	}

	private IEnumerator setMovePathRotations(float time, Vector3[] pathNodes, GameObject gameGO)
	{
		float nodeInterval = time / (float)(pathNodes.Length - 1);
		for (int i = 1; i < pathNodes.Length - 1; i++)
		{
			yield return new WaitForSeconds(nodeInterval);
			Vector3 targetPosition = pathNodes[i + 1] - gameGO.gameObject.transform.position;
			Quaternion rotation = Quaternion.LookRotation(targetPosition, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			gameGO.transform.rotation = rotation;
		}
	}

	private IEnumerator setBossTriggers(float itime, BossScript theBoss)
	{
		theBoss.SetCollidersTrigger(flag: true);
		yield return new WaitForSeconds(itime);
		theBoss.SetCollidersTrigger(flag: false);
	}

	public void destroyObjectCallHandler()
	{
		BossScript boss = PlayScene.instance.GetBoss();
		GameObject gameObject = UnityEngine.Object.Instantiate(rocketForce) as GameObject;
		Quaternion rotation = boss.body.gameObject.transform.rotation;
		gameObject.gameObject.transform.rotation = rotation;
		gameObject.gameObject.transform.position = boss.body.gameObject.transform.position;
		gameObject.gameObject.transform.parent = boss.body.gameObject.transform;
		FixedJoint fixedJoint = gameObject.AddComponent<FixedJoint>();
		fixedJoint.connectedBody = boss.body.gameObject.rigidbody;
		fixedJoint.breakForce = 13500f;
	}
}
