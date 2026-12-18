using UnityEngine;

public class HighSchoolRightDeskScript : StageObjectScript
{
	public string openImageName;

	public string closedImageName;

	public AudioClip soundOpening;

	public HighSchoolKeyScript theKey;

	protected bool deskOpen;

	protected override void Start()
	{
		base.Start();
		deskOpen = false;
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		base.ClickAction(iBeganPos, iCurrentPos);
		if (deskOpen)
		{
			GHTool.SwitchImageTo(base.gameObject, closedImageName);
			theKey.Hide();
			theKey.gameObject.collider.enabled = false;
		}
		else
		{
			GHTool.SwitchImageTo(base.gameObject, openImageName);
			theKey.Show();
			theKey.gameObject.collider.enabled = true;
		}
		GHTool.PlaySound(soundOpening, base.transform.position);
		deskOpen = !deskOpen;
	}
}
