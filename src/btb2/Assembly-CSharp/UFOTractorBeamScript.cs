using UnityEngine;

public class UFOTractorBeamScript : MonoBehaviour
{
	public GameObject TractorBeamPS;

	public AudioRepeatScript audioRepeatScript;

	private GameObject TractorBeamPSGO;

	private bool isActive;

	private Transform thisTransform;

	private BossScript boss;

	protected virtual void Start()
	{
		thisTransform = base.transform;
	}

	protected virtual void OnTriggerStay(Collider iCollider)
	{
		if (isActive && iCollider.gameObject.tag == GHConst.TAG_BODY_PART && iCollider.name.Contains("body"))
		{
			if (boss == null)
			{
				boss = PlayScene.instance.GetBoss();
			}
			Vector3 force = (thisTransform.parent.transform.position - boss.body.transform.position) * 700f * Time.deltaTime;
			while (force.y < 700f * Time.deltaTime && force.y > 0f)
			{
				force *= 1.2f;
			}
			if (boss.body.rigidbody.velocity.sqrMagnitude > 2f)
			{
				boss.body.rigidbody.velocity = Vector3.zero;
			}
			boss.body.rigidbody.AddForce(force, ForceMode.Acceleration);
		}
	}

	protected virtual void OnDestroy()
	{
		if (TractorBeamPSGO != null)
		{
			Object.Destroy(TractorBeamPSGO);
		}
	}

	public void EnableTractorBeam()
	{
		if (TractorBeamPSGO == null && TractorBeamPS != null)
		{
			TractorBeamPSGO = Object.Instantiate(TractorBeamPS, thisTransform.position, Quaternion.identity) as GameObject;
		}
		if (TractorBeamPSGO != null)
		{
			TractorBeamPSGO.transform.parent = thisTransform;
		}
		isActive = true;
		if (audioRepeatScript != null)
		{
			audioRepeatScript.StartLoop();
		}
	}

	public void DisableTractorBeam()
	{
		if (TractorBeamPSGO != null)
		{
			Object.Destroy(TractorBeamPSGO);
		}
		isActive = false;
		if (audioRepeatScript != null)
		{
			audioRepeatScript.StopLoop();
		}
	}
}
