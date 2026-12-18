using UnityEngine;

public class ClosePanelScript : MonoBehaviour
{
	public tk2dButton closeButton;

	public bool playSound;

	private void Start()
	{
		closeButton.ButtonPressedEvent += ClosePanelDelegate;
		closeButton.viewCamera = PlayScene.instance.HUDCamera;
	}

	public void ClosePanelDelegate(tk2dButton iSender)
	{
		if (playSound)
		{
			GHTool.PlaySound(Sound.soundButtonClick);
		}
		Object.Destroy(base.gameObject);
	}
}
