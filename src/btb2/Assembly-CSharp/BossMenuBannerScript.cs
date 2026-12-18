using System;
using UnityEngine;

public class BossMenuBannerScript : MonoBehaviour
{
	public delegate void BossMenuItemClickedDelegate(BossID iBossID);

	public GameObject faceTextureGO;

	public tk2dSprite bossIcon;

	public SpriteText bossName;

	public UIButton clickAreaPlay;

	public UIButton clickAreaEdit;

	public tk2dSprite bossBody;

	public SpriteText PLAY;

	public SpriteText EDIT;

	public BossMenuItemClickedDelegate bossMenuItemClickedDelegate;

	public void InitScript(BossID iBossID, BossMenuItemClickedDelegate iBossMenuItemClickedDelegate)
	{
		faceTextureGO.SetActive(value: false);
		bossName.Text = GameModel.instance.playerInfo.customBossName;
		bossIcon.color = GHConst.COLOR_REGULAR;
		clickAreaPlay.AddInputDelegate(ClickBossBannerPlay);
		clickAreaEdit.AddInputDelegate(ClickBossBannerEdit);
		bossMenuItemClickedDelegate = (BossMenuItemClickedDelegate)Delegate.Combine(bossMenuItemClickedDelegate, iBossMenuItemClickedDelegate);
		SetFont();
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(ChangedLanguageHandler));
	}

	private void OnDestroy()
	{
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(ChangedLanguageHandler));
	}

	private void SetFont()
	{
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetCustomBossBannerFont(PLAY);
		fontModel.SetCustomBossBannerFont(EDIT);
		PLAY.Text = Localization.GetLocalizedString(140);
		EDIT.Text = Localization.GetLocalizedString(141);
	}

	private void ChangedLanguageHandler(Language iLanguage)
	{
		SetFont();
	}

	private void ClickBossBannerPlay(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP && bossMenuItemClickedDelegate != null)
		{
			bossMenuItemClickedDelegate(BossID.BossCustom);
		}
	}

	private void ClickBossBannerEdit(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP && bossMenuItemClickedDelegate != null)
		{
			bossMenuItemClickedDelegate(BossID.BossEdit);
		}
	}

	public void RefreshFaceImage()
	{
		if (!faceTextureGO.activeSelf)
		{
			faceTextureGO.SetActive(value: true);
		}
		if ((bool)faceTextureGO)
		{
			faceTextureGO.renderer.material.mainTexture = GameModel.instance.playerInfo.customBossFace;
		}
		if (bossBody != null)
		{
			int customBossCostume = (int)GameModel.instance.playerInfo.customBossCostume;
			bossBody.spriteId = bossBody.GetSpriteIdByName("CustomBossCostume" + customBossCostume);
		}
	}
}
