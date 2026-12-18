using System.Collections;
using UnityEngine;

public class CandyCaneLauncherScript : LauncherScript
{
	public GameObject magnumTrigger;

	public GameObject gunPump;

	protected float orientation;

	private Vector3 origPos = Vector3.zero;

	protected override void Start()
	{
		base.Start();
		origPos = gunPump.gameObject.transform.localPosition;
		orientation = base.gameObject.transform.localScale.x;
	}

	public override void FireLauncherAction()
	{
		base.FireLauncherAction();
		AnimateMagnum();
	}

	private void AnimateMagnum()
	{
		StopCoroutine("'AnimateMagnumTrigger");
		StopCoroutine("'AnimatePump");
		StartCoroutine(AnimateMagnumTrigger());
		StartCoroutine(AnimatePump());
	}

	private IEnumerator AnimatePump()
	{
		if (gunPump != null)
		{
			yield return new WaitForSeconds(0.25f);
			Vector3 ipos = origPos;
			ipos.y += 0.2f;
			GHUtility.MoveTo(gunPump, ipos, 0.07f);
			yield return new WaitForSeconds(0.1f);
			GHUtility.MoveTo(gunPump, origPos, 0.07f);
		}
	}

	private IEnumerator AnimateMagnumTrigger()
	{
		if (magnumTrigger == null)
		{
			Transform tempGO = base.gameObject.transform.FindChild("magnumTrigger");
			if (tempGO != null)
			{
				magnumTrigger = tempGO.gameObject;
			}
		}
		if (magnumTrigger != null)
		{
			float rotateAmount = -40f;
			if (orientation == -1f)
			{
				rotateAmount = 40f;
			}
			GHUtility.RotateTo(magnumTrigger, new Vector3(0f, 0f, rotateAmount), 0.1f);
			yield return new WaitForSeconds(0.1f);
			GHUtility.RotateTo(magnumTrigger, new Vector3(0f, 0f, 0f), 0.1f);
		}
	}
}
