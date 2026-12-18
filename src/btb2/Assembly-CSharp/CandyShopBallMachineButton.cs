using System.Collections;
using UnityEngine;

public class CandyShopBallMachineButton : StageObjectScript
{
	public tk2dSprite spinnerSprite;

	private bool buttonPressable = true;

	public CandyShopStageScript stageScript;

	public AudioClip spinSound;

	public AudioClip spinSound2;

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		if (buttonPressable)
		{
			buttonPressable = false;
			StartCoroutine(AnimateButton());
		}
	}

	private IEnumerator AnimateButton()
	{
		yield return new WaitForSeconds(0.1f);
		spinnerSprite.SetSprite("CandyShopSpinner1");
		GHTool.PlaySound(spinSound, base.transform.position);
		yield return new WaitForSeconds(0.3f);
		spinnerSprite.SetSprite("CandyShopSpinner2");
		GHTool.PlaySound(spinSound2, base.transform.position);
		yield return new WaitForSeconds(0.3f);
		spinnerSprite.SetSprite("CandyShopSpinner0");
		buttonPressable = true;
		stageScript.EjectGumball();
	}
}
