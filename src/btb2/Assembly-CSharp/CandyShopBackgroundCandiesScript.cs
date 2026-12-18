using UnityEngine;

public class CandyShopBackgroundCandiesScript : StageObjectScript
{
	private bool buttonPressable = true;

	public CandyShopStageScript stageScript;

	public ParticleSystem destroyPS;

	public ParticleSystem createPS;

	protected override void Start()
	{
		base.Start();
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		if (buttonPressable)
		{
			destroyPS.Emit(30);
			stageScript.HandleBGCandyButton();
			buttonPressable = false;
			base.renderer.enabled = false;
		}
	}

	public void Reenable()
	{
		createPS.Emit(30);
		buttonPressable = true;
		base.renderer.enabled = true;
	}
}
