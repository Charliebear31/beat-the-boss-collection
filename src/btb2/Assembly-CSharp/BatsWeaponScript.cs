using System.Collections;
using UnityEngine;

public class BatsWeaponScript : ShurikenWeaponScript
{
	public GameObject batWingLeft;

	public GameObject batWingRight;

	public float flapTime = 0.125f;

	protected override void Start()
	{
		base.Start();
		StartCoroutine("DelayWingsDown", 0.1f);
	}

	protected new void OnTriggerEnter(Collider iCollision)
	{
		GHTool.PlaySound(collideBossSounds, iCollision.transform.position);
		if (GameModel.instance.serverVars.isInReview || GameModel.instance.BelowLevelToHaveBlood())
		{
			explosionPSOnBossPrefab[0] = null;
			explosionPSOnBossPrefab[1] = null;
			explosionPSRROnBossPrefab[0] = null;
			explosionPSRROnBossPrefab[1] = null;
		}
		base.OnTriggerEnter(iCollision);
	}

	private IEnumerator DelayWingsDown(float sleep)
	{
		if (batWingLeft != null && batWingRight != null)
		{
			yield return new WaitForSeconds(sleep);
			Vector3 LeftWingAngle = new Vector3(0f, 0f, 120f);
			Vector3 RightWingAngle = new Vector3(0f, 0f, -120f);
			Quaternion LocRot = Quaternion.identity;
			LocRot.eulerAngles = RightWingAngle;
			GHTool.RotateTo(batWingRight, LocRot.eulerAngles, flapTime);
			LocRot.eulerAngles = LeftWingAngle;
			GHTool.RotateTo(batWingLeft, LocRot.eulerAngles, flapTime);
			StartCoroutine("DelayWingsUp", flapTime);
		}
	}

	private IEnumerator DelayWingsUp(float sleep)
	{
		if (batWingLeft != null && batWingRight != null)
		{
			yield return new WaitForSeconds(sleep);
			Vector3 LeftWingAngle = new Vector3(0f, 0f, 0f);
			Vector3 RightWingAngle = new Vector3(0f, 0f, 0f);
			Quaternion LocRot = Quaternion.identity;
			LocRot.eulerAngles = RightWingAngle;
			GHTool.RotateTo(batWingRight, LocRot.eulerAngles, flapTime);
			LocRot.eulerAngles = LeftWingAngle;
			GHTool.RotateTo(batWingLeft, LocRot.eulerAngles, flapTime);
			StartCoroutine("DelayWingsDown", flapTime);
		}
	}
}
