using System.Collections;
using UnityEngine;

public class CustomBossCropperBackgroundScript : CustomBossButtonScript
{
	public Transform textureTransform;

	public GameObject cropperReticle;

	public GameObject cropperButton;

	public tk2dSprite[] mask = new tk2dSprite[5];

	private Vector3[] lastPos = new Vector3[PlaySceneController.maxFingers + 1];

	private Vector3 originalTextureScale = Vector3.one;

	private float zoomScale = 1f;

	private float originalBoundHeight;

	private float originalBoundWidth;

	private float boundHeight;

	private float boundWidth;

	private float boundOffset;

	private float pixelsPerUnit;

	private int cropSize;

	private float cropperUnitLength = 0.8f;

	private float zoomMax = 5f;

	private float zoomMin = 0.5f;

	private int fingersTouching;

	private bool[] fingerActive = new bool[PlaySceneController.maxFingers + 1];

	private Vector3[] fingerPos = new Vector3[PlaySceneController.maxFingers + 1];

	private int MAXFINGER = PlaySceneController.maxFingers + 1;

	private Vector3[] rotation = new Vector3[4]
	{
		new Vector3(90f, 180f, 0f),
		new Vector3(0f, 270f, 90f),
		new Vector3(-90f, 0f, 0f),
		new Vector3(0f, 90f, -90f)
	};

	private int currentRotation;

	private bool canMove = true;

	public override void TouchAction(GameObject iTouchedGO, int index, Vector3 iBeganPos, Vector3 iCurrentPos, TouchType iTouchType)
	{
		if (!canMove || textureTransform == null)
		{
			return;
		}
		StopCoroutine("FadeToDark");
		StartCoroutine("FadeToDark");
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			lastPos[index] = iCurrentPos;
			break;
		case TouchType.OnMoved:
			if (fingersTouching < 2 && !fingerActive[index])
			{
				fingerActive[index] = true;
				fingersTouching++;
			}
			if (fingerActive[index])
			{
				fingerPos[index] = iCurrentPos;
			}
			if (fingersTouching == 1)
			{
				Vector3 vector = iCurrentPos - lastPos[index];
				Vector3 localPosition = textureTransform.localPosition + vector;
				if (localPosition.x > boundWidth)
				{
					localPosition.x = boundWidth;
				}
				if (localPosition.x < 0f - boundWidth)
				{
					localPosition.x = 0f - boundWidth;
				}
				if (localPosition.y > boundHeight)
				{
					localPosition.y = boundHeight;
				}
				if (localPosition.y < 0f - boundHeight)
				{
					localPosition.y = 0f - boundHeight;
				}
				textureTransform.localPosition = localPosition;
			}
			if (fingersTouching == 2)
			{
				int num = -1;
				for (int i = 0; i < MAXFINGER; i++)
				{
					if (i != index && fingerActive[i])
					{
						num = i;
						break;
					}
				}
				Vector3 vector2 = lastPos[index] - lastPos[num];
				zoomScale *= (iCurrentPos - lastPos[num]).sqrMagnitude / vector2.sqrMagnitude;
				if (zoomScale > zoomMax)
				{
					zoomScale = zoomMax;
				}
				if (zoomScale < zoomMin)
				{
					zoomScale = zoomMin;
				}
				textureTransform.localScale = originalTextureScale * zoomScale;
				boundWidth = originalBoundWidth * zoomScale - boundOffset;
				boundHeight = originalBoundHeight * zoomScale - boundOffset;
				Vector3 localPosition2 = textureTransform.localPosition;
				if (localPosition2.x > boundWidth)
				{
					localPosition2.x = boundWidth;
				}
				if (localPosition2.x < 0f - boundWidth)
				{
					localPosition2.x = 0f - boundWidth;
				}
				if (localPosition2.y > boundHeight)
				{
					localPosition2.y = boundHeight;
				}
				if (localPosition2.y < 0f - boundHeight)
				{
					localPosition2.y = 0f - boundHeight;
				}
				textureTransform.localPosition = localPosition2;
				if (Input.touchCount < 2)
				{
					for (int j = 0; j < MAXFINGER; j++)
					{
						fingerActive[j] = false;
					}
					fingersTouching = 0;
				}
			}
			lastPos[index] = iCurrentPos;
			break;
		case TouchType.OnEnded:
			fingerActive[index] = false;
			if (fingersTouching > 0)
			{
				fingersTouching--;
			}
			break;
		}
	}

	public void SetDimensions(int PixelWidth, int PixelHeight, bool isCroppedImage)
	{
		pixelsPerUnit = (float)Screen.height / (PlayScene.instance.mainCamera.orthographicSize * 2f);
		originalBoundHeight = (float)PixelHeight / 2f / pixelsPerUnit;
		originalBoundWidth = (float)PixelWidth / 2f / pixelsPerUnit;
		originalTextureScale = textureTransform.localScale;
		cropSize = (int)(cropperUnitLength * pixelsPerUnit);
		boundOffset = (float)cropSize / 2f / pixelsPerUnit;
		boundHeight = originalBoundHeight - boundOffset;
		boundWidth = originalBoundWidth - boundOffset;
		if (PixelHeight < PixelWidth)
		{
			zoomMin = cropperUnitLength / ((float)PixelHeight / pixelsPerUnit);
		}
		else
		{
			zoomMin = cropperUnitLength / ((float)PixelWidth / pixelsPerUnit);
		}
		if (PixelWidth < cropSize || PixelHeight < cropSize || isCroppedImage)
		{
			zoomScale = zoomMin;
			textureTransform.localScale = originalTextureScale * zoomScale;
			boundWidth = originalBoundWidth * zoomScale - boundOffset;
			boundHeight = originalBoundHeight * zoomScale - boundOffset;
		}
		if (isCroppedImage)
		{
			canMove = false;
			mask[0].color = Color.white;
			for (int i = 1; i < 5; i++)
			{
				mask[i].color = Color.black;
			}
		}
		else
		{
			StartCoroutine("FadeToDark");
		}
	}

	public void Crop(Texture2D texture)
	{
		if (!(textureTransform == null))
		{
			float num = (float)cropSize / zoomScale;
			float num2 = 0f - textureTransform.localPosition.x;
			float num3 = 0f - textureTransform.localPosition.y;
			if (currentRotation == 1)
			{
				float num4 = num2;
				num2 = 0f - num3;
				num3 = num4;
			}
			else if (currentRotation == 2)
			{
				num2 = 0f - num2;
				num3 = 0f - num3;
			}
			else if (currentRotation == 3)
			{
				float num4 = num2;
				num2 = num3;
				num3 = 0f - num4;
			}
			num2 = texture.width / 2 + (int)(num2 * pixelsPerUnit / zoomScale - num / 2f);
			num3 = texture.height / 2 + (int)(num3 * pixelsPerUnit / zoomScale - num / 2f);
			CropImage.Crop(texture, (int)num, (int)num, (int)num2, (int)num3);
			CropImage.Rotate(texture, currentRotation);
		}
	}

	public void Rotate()
	{
		StopCoroutine("FadeToDark");
		StartCoroutine("FadeToDark");
		if (textureTransform != null)
		{
			GHTool.StopAnimation(textureTransform.gameObject);
			currentRotation = (currentRotation + 1) % 4;
			GHTool.RotateTo(textureTransform.gameObject, rotation[currentRotation], 0.5f, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
			float num = originalBoundHeight;
			originalBoundHeight = originalBoundWidth;
			originalBoundWidth = num;
			boundWidth = originalBoundWidth * zoomScale - boundOffset;
			boundHeight = originalBoundHeight * zoomScale - boundOffset;
			Vector3 localPosition = textureTransform.localPosition;
			if (localPosition.x > boundWidth)
			{
				localPosition.x = boundWidth;
			}
			if (localPosition.x < 0f - boundWidth)
			{
				localPosition.x = 0f - boundWidth;
			}
			if (localPosition.y > boundHeight)
			{
				localPosition.y = boundHeight;
			}
			if (localPosition.y < 0f - boundHeight)
			{
				localPosition.y = 0f - boundHeight;
			}
			textureTransform.localPosition = localPosition;
		}
	}

	protected void OnDestroy()
	{
		if (textureTransform != null)
		{
			textureTransform.localPosition = Vector3.zero;
			textureTransform.localScale *= zoomScale;
			textureTransform.rotation = Quaternion.Euler(rotation[0]);
		}
		Resources.UnloadUnusedAssets();
	}

	private IEnumerator FadeToDark()
	{
		if (mask != null)
		{
			Color alphaZero = new Color(1f, 1f, 1f, 0f);
			Color alphaZeroBlack = new Color(0f, 0f, 0f, 0f);
			mask[0].color = alphaZero;
			for (int j = 1; j < 5; j++)
			{
				mask[j].color = alphaZeroBlack;
			}
			yield return new WaitForSeconds(0f);
			while (mask[0].color.a < 1f)
			{
				alphaZero.a += 0.02f;
				alphaZeroBlack.a += 0.02f;
				mask[0].color = alphaZero;
				for (int i = 1; i < 5; i++)
				{
					mask[i].color = alphaZeroBlack;
				}
				yield return new WaitForSeconds(0.01f);
			}
		}
		yield return null;
	}
}
