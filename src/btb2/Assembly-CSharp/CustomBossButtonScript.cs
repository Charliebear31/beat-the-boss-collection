using UnityEngine;

public class CustomBossButtonScript : MonoBehaviour
{
	public enum ButtonType
	{
		CropButton,
		RotateButton,
		TextureMesh,
		Other,
		CameraButton,
		CostumeButton,
		AlbumButton
	}

	public ButtonType buttonType;

	public CustomBossImageCropperScript customBossImageCropperScript;

	public virtual void TouchAction(GameObject iTouchedGO, int index, Vector3 iBeganPos, Vector3 iCurrentPos, TouchType iTouchType)
	{
		if (iTouchType == TouchType.OnBegan && customBossImageCropperScript != null)
		{
			if (buttonType == ButtonType.CropButton)
			{
				customBossImageCropperScript.Crop();
			}
			else if (buttonType == ButtonType.RotateButton)
			{
				customBossImageCropperScript.Rotate();
			}
			else if (buttonType == ButtonType.CostumeButton)
			{
				customBossImageCropperScript.SwitchCostume();
			}
			else if (buttonType == ButtonType.CameraButton)
			{
				PlayScene.instance.CreateLoadingScreen();
				GHPlugin.GetCameraPhotoPath();
				Object.Destroy(customBossImageCropperScript.gameObject);
			}
			else if (buttonType == ButtonType.AlbumButton)
			{
				PlayScene.instance.CreateLoadingScreen();
				GHPlugin.GetPhotoAlbumPath();
				Object.Destroy(customBossImageCropperScript.gameObject);
			}
		}
	}
}
