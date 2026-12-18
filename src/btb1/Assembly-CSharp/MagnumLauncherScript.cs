using System.Collections;
using UnityEngine;

public class MagnumLauncherScript : LauncherScript
{
	protected GameObject magnumCylinder;

	protected GameObject magnumTrigger;

	protected GameObject magnumHammer;

	protected float orientation;

	protected override void Start()
	{
		base.Start();
		Transform transform = base.gameObject.transform.FindChild("magnumCylinder");
		if (transform != null)
		{
			magnumCylinder = transform.gameObject;
		}
		Transform transform2 = base.gameObject.transform.FindChild("magnumTrigger");
		if (transform2 != null)
		{
			magnumTrigger = transform2.gameObject;
		}
		Transform transform3 = base.gameObject.transform.FindChild("magnumHammer");
		if (transform3 != null)
		{
			magnumHammer = transform3.gameObject;
		}
		orientation = base.gameObject.transform.localScale.x;
	}

	protected override void Update()
	{
		base.Update();
	}

	public override void FireLauncherAction()
	{
		base.FireLauncherAction();
		AnimateMagnum();
	}

	private void AnimateMagnum()
	{
		StartCoroutine(AnimateMagnumCylinder());
		StartCoroutine(AnimateMagnumTrigger());
		StartCoroutine(AnimateMagnumHammer());
	}

	private IEnumerator AnimateMagnumCylinder()
	{
		if (magnumCylinder == null)
		{
			Transform tempGO = base.gameObject.transform.FindChild("magnumCylinder");
			if (tempGO != null)
			{
				magnumCylinder = tempGO.gameObject;
			}
		}
		if (magnumCylinder != null)
		{
			GHUtility.ScaleTo(magnumCylinder, new Vector3(orientation, 1f, 1f), 0.1f);
			yield return new WaitForSeconds(0.02f);
			GHUtility.ScaleTo(magnumCylinder, new Vector3(0f - orientation, 1f, 1f), 0.1f);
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
			GHUtility.RotateTo(magnumTrigger, new Vector3(0f, 0f, rotateAmount), 0.2f);
			yield return new WaitForSeconds(0.02f);
			GHUtility.RotateTo(magnumTrigger, new Vector3(0f, 0f, 0f), 0.2f);
		}
	}

	private IEnumerator AnimateMagnumHammer()
	{
		if (magnumHammer == null)
		{
			Transform tempGO = base.gameObject.transform.FindChild("magnumHammer");
			if (tempGO != null)
			{
				magnumHammer = tempGO.gameObject;
			}
		}
		if (magnumHammer != null)
		{
			float rotateAmount = 40f;
			if (orientation == -1f)
			{
				rotateAmount = 140f;
			}
			GHUtility.RotateTo(magnumHammer, new Vector3(0f, 0f, rotateAmount), 0.1f);
			yield return new WaitForSeconds(0.03f);
			GHUtility.RotateTo(magnumHammer, new Vector3(0f, 0f, 0f), 0.1f);
		}
	}
}
