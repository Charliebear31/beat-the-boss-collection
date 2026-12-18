using System;
using UnityEngine;

public class SkinMenuItemScript : MonoBehaviour
{
	public delegate void SkinMenuItemClickedDelegate(SkinID iSkinID);

	public static float gradientTexX;

	public static float gradientTexY;

	public static bool staticInitialized;

	public GameObject skinIcon;

	public GameObject selectBox;

	public GameObject newIcon;

	public GameObject lockedIcon;

	public SpriteText displayName;

	public SpriteText lockedLevelText;

	public UIButton clickArea;

	public UIButton newIconClickArea;

	private SkinID skinID;

	private SkinInfo info;

	public SkinMenuItemClickedDelegate skinMenuItemClickedDelegate;

	public bool needToShowNewIconOnActivate { get; private set; }

	private void Start()
	{
		selectBox.SetActive(value: false);
		if (newIcon != null)
		{
			newIcon.SetActive(value: false);
		}
		if (skinID != 0 && !GameModel.instance.skinModel.allSkinInfo[skinID].IsSkinLocked())
		{
			lockedIcon.SetActive(value: false);
		}
		if (needToShowNewIconOnActivate)
		{
			UnlockCustomizationIcon();
		}
	}

	public void InitScript(SkinID iSkinID, SkinMenuItemClickedDelegate iSkinMenuItemClickedDelegate)
	{
		clickArea.AddInputDelegate(SkinMenuItemHandler);
		if (newIconClickArea != null)
		{
			newIconClickArea.AddInputDelegate(SkinMenuItemHandler);
		}
		skinID = iSkinID;
		if (skinID == SkinID.None)
		{
			skinMenuItemClickedDelegate = (SkinMenuItemClickedDelegate)Delegate.Combine(skinMenuItemClickedDelegate, iSkinMenuItemClickedDelegate);
			return;
		}
		info = GameModel.instance.skinModel.GetSkinInfo(skinID);
		if (info == null)
		{
			Debug.LogWarning("Cannot find SkinID in SkinInfo: " + iSkinID);
			return;
		}
		displayName.Text = info.skinName;
		skinMenuItemClickedDelegate = (SkinMenuItemClickedDelegate)Delegate.Combine(skinMenuItemClickedDelegate, iSkinMenuItemClickedDelegate);
		if (!staticInitialized)
		{
			Texture texture = skinIcon.GetComponent<Renderer>().material.GetTexture("_MainTex");
			gradientTexX = texture.width;
			gradientTexY = texture.height;
			staticInitialized = true;
		}
		Texture skinFrom = GHTool.GetSkinFrom(skinID);
		float x = gradientTexX / (float)skinFrom.width;
		float y = gradientTexY / (float)skinFrom.height;
		skinIcon.GetComponent<Renderer>().material.SetTextureScale("_MainTex2", 0.5f * new Vector2(x, y));
		skinIcon.GetComponent<Renderer>().material.SetTexture("_MainTex2", skinFrom);
		if (info.IsSkinLocked())
		{
			lockedLevelText.Text = info.levelToUnlock + string.Empty;
		}
	}

	private void SkinMenuItemHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			if (newIcon != null)
			{
				newIcon.SetActive(value: false);
			}
			if (skinMenuItemClickedDelegate != null)
			{
				skinMenuItemClickedDelegate(skinID);
			}
		}
	}

	public void ToggleSelectBox(bool turnOn)
	{
		selectBox.SetActive(turnOn);
	}

	public SkinID GetSkinID()
	{
		return skinID;
	}

	public void UnlockCustomizationIcon()
	{
		if (newIcon != null)
		{
			newIcon.SetActive(value: true);
			if (!base.gameObject.activeInHierarchy)
			{
				needToShowNewIconOnActivate = true;
			}
			else
			{
				needToShowNewIconOnActivate = false;
			}
		}
		lockedIcon.SetActive(value: false);
	}
}
