using UnityEngine;

public class MapStagePanelScript : MonoBehaviour
{
	protected StageID stageID = StageID.None;

	public tk2dSprite previewSprite;

	public SpriteText stageNameLabel;

	protected StageInfo myInfo;

	protected bool initialized;

	protected MapStageScript callingButton;

	public virtual void InitializePanel(StageID theStageID, MapStageScript iCallingButton)
	{
		SetFont();
		stageID = theStageID;
		callingButton = iCallingButton;
		previewSprite.spriteId = previewSprite.GetSpriteIdByName("stageThumb" + stageID);
		myInfo = GameModel.instance.GetStageInfo(stageID);
		stageNameLabel.Text = myInfo.GetStageName();
	}

	private void SetFont()
	{
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetMapStageNameFont(stageNameLabel);
	}
}
