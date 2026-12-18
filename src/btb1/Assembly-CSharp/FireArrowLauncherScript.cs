using System.Collections;
using UnityEngine;

public class FireArrowLauncherScript : LauncherScript
{
	public GameObject stringRelaxed;

	public GameObject stringStretched;

	protected override void Start()
	{
		base.Start();
		if (stringRelaxed == null)
		{
			Transform transform = base.gameObject.transform.FindChild("StringRelaxed");
			if (transform != null)
			{
				stringRelaxed = transform.gameObject;
			}
		}
		if (stringStretched == null)
		{
			Transform transform2 = base.gameObject.transform.FindChild("StringStretched");
			if (transform2 != null)
			{
				stringStretched = transform2.gameObject;
			}
		}
		if (stringRelaxed != null)
		{
			stringRelaxed.renderer.enabled = false;
		}
	}

	protected override void Update()
	{
		base.Update();
	}

	public override void FireLauncherAction()
	{
		stringStretched.renderer.enabled = false;
		stringRelaxed.renderer.enabled = true;
		StartCoroutine(ReloadArrowAnimation());
	}

	protected IEnumerator ReloadArrowAnimation()
	{
		yield return new WaitForSeconds(0.1f);
		stringStretched.renderer.enabled = true;
		stringRelaxed.renderer.enabled = false;
	}
}
