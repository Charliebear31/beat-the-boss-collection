using System.Collections;
using UnityEngine;

public class CandyShopCeilingButtonScript : StageObjectScript
{
	private bool buttonPressable = true;

	public CandyShopStageScript stageScript;

	protected override void Start()
	{
		base.Start();
		base.renderer.enabled = false;
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		if (buttonPressable)
		{
			stageScript.HandleCandyButton();
			buttonPressable = false;
			base.renderer.enabled = true;
			StartCoroutine(ResetButton(10f));
		}
	}

	private IEnumerator ResetButton(float time)
	{
		yield return new WaitForSeconds(time);
		buttonPressable = true;
		base.renderer.enabled = false;
	}
}
