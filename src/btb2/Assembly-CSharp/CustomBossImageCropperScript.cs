using System.Collections;
using UnityEngine;

public class CustomBossImageCropperScript : MonoBehaviour
{
	public GameObject textureMesh;

	public GameObject cropper;

	public GameObject BlackBG;

	public GameObject cropperButton;

	public GameObject rotateButton;

	public GameObject cameraButton;

	public GameObject costumeButton;

	public GameObject albumButton;

	public CustomBossCropperBackgroundScript BGScript;

	public tk2dSprite currentBossCostume;

	public tk2dSprite nextBossCostume;

	private Texture2D texture;

	private float meshRatio = 1f;

	private float pixelsPerUnit;

	private float meshUnits = 10f;

	private int cropSize = 256;

	private bool isDoneCropping;

	private int currentBossCostumeIndex;

	private bool canSwitchCostume = true;

	private float ScreenHeight = 1f;

	private float ScreenWidth = 1f;

	protected void Start()
	{
		ScreenHeight = PlayScene.instance.mainCamera.orthographicSize;
		ScreenWidth = PlayScene.instance.mainCamera.aspect * ScreenHeight;
		if (textureMesh != null)
		{
			textureMesh.transform.parent = PlayScene.instance.HUDCamera.transform;
		}
		if (cropperButton != null)
		{
			cropperButton.transform.localPosition = new Vector3(ScreenWidth - 0.2f, 0.2f - ScreenHeight, -1f);
		}
		float num = (ScreenHeight - 0.2f) * 2f / 3f;
		if (cameraButton != null)
		{
			cameraButton.transform.localPosition = new Vector3(0f - ScreenWidth + 0.2f, ScreenHeight - 0.2f, -1f);
		}
		if (albumButton != null)
		{
			albumButton.transform.localPosition = new Vector3(0f - ScreenWidth + 0.2f, ScreenHeight - 0.2f - num * 1f, -1f);
		}
		if (rotateButton != null)
		{
			rotateButton.transform.localPosition = new Vector3(0f - ScreenWidth + 0.2f, ScreenHeight - 0.2f - num * 2f, -1f);
		}
		if (costumeButton != null)
		{
			costumeButton.transform.localPosition = new Vector3(0f - ScreenWidth + 0.2f, ScreenHeight - 0.2f - num * 3f, -1f);
		}
		if (currentBossCostume != null)
		{
			currentBossCostume.transform.localPosition = new Vector3(0f, -0.52f, -1f);
			currentBossCostumeIndex = (int)GameModel.instance.playerInfo.customBossCostume;
			currentBossCostume.spriteId = currentBossCostume.GetSpriteIdByName("CustomBossCostume" + currentBossCostumeIndex);
		}
		GameModel.canShowQuitAlert = false;
	}

	protected void OnDestroy()
	{
		if (textureMesh != null)
		{
			Object.Destroy(textureMesh);
		}
		GameModel.canShowQuitAlert = true;
	}

	public void SetTexture(Texture2D iTexture, bool iIsCroppedImage)
	{
		texture = iTexture;
		textureMesh.renderer.material.mainTexture = texture;
		UpdateMeshRatio();
		if (BGScript != null)
		{
			BGScript.SetDimensions(texture.width, texture.height, iIsCroppedImage);
		}
	}

	private void UpdateMeshRatio()
	{
		pixelsPerUnit = (float)Screen.height / (PlayScene.instance.mainCamera.orthographicSize * 2f);
		meshRatio = (float)texture.height / (pixelsPerUnit * meshUnits);
		textureMesh.transform.localScale = new Vector3(meshRatio * ((float)texture.width / (float)texture.height), meshRatio, meshRatio);
	}

	public void Crop()
	{
		if (BlackBG != null)
		{
			BlackBG.transform.position += new Vector3(0f, 0f, -5f);
		}
		if (BGScript != null)
		{
			BGScript.Crop(texture);
		}
		if (textureMesh != null)
		{
			Object.Destroy(textureMesh);
		}
		TextureScale.Point(texture, cropSize, cropSize);
		GameModel.instance.playerInfo.SetCustomBossCostume((BossID)currentBossCostumeIndex);
		isDoneCropping = true;
	}

	public void Rotate()
	{
		if (BGScript != null)
		{
			BGScript.Rotate();
		}
	}

	public void SwitchCostume()
	{
		if (canSwitchCostume)
		{
			canSwitchCostume = false;
			int num = currentBossCostumeIndex;
			BossInfo bossInfo;
			do
			{
				num = (num + 1) % (GHConst.BOSS_ID_COUNT - 1);
				bossInfo = GameModel.instance.GetBossInfo((BossID)num);
			}
			while (bossInfo == null || bossInfo.bossPurchaseState != BossPurchaseState.Unlocked || currentBossCostume.GetSpriteIdByName("CustomBossCostume" + num) == 0);
			if (currentBossCostumeIndex != num)
			{
				nextBossCostume.spriteId = nextBossCostume.GetSpriteIdByName("CustomBossCostume" + num);
				currentBossCostumeIndex = num;
				StartCoroutine(SwitchCostumeAnimate());
			}
		}
	}

	private IEnumerator SwitchCostumeAnimate()
	{
		float offset = 0.5f;
		float timeToSwitch = 0.5f;
		Vector3 leftPos = new Vector3(0f - ScreenWidth - offset, -0.52f, -1f);
		Vector3 midPos = new Vector3(0f, -0.52f, -1f);
		Vector3 rightPos = new Vector3(ScreenWidth + offset, -0.52f, -1f);
		currentBossCostume.transform.localPosition = midPos;
		nextBossCostume.transform.localPosition = leftPos;
		GHTool.MoveTo(currentBossCostume.gameObject, rightPos, timeToSwitch, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
		GHTool.MoveTo(nextBossCostume.gameObject, midPos, timeToSwitch, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
		yield return new WaitForSeconds(timeToSwitch + 0.2f);
		GHTool.StopAnimation(currentBossCostume.gameObject);
		GHTool.StopAnimation(nextBossCostume.gameObject);
		currentBossCostume.transform.localPosition = rightPos;
		nextBossCostume.transform.localPosition = midPos;
		currentBossCostume.spriteId = nextBossCostume.spriteId;
		canSwitchCostume = true;
	}

	public IEnumerator WaitForCrop()
	{
		while (!isDoneCropping)
		{
			yield return new WaitForSeconds(0.5f);
		}
		yield return null;
	}
}
