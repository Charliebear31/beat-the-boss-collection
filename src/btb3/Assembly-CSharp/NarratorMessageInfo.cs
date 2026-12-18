public class NarratorMessageInfo
{
	private string[] message = new string[GHConst.LANGUAGE_COUNT];

	public NarratorMessageID narratorMessageID { get; private set; }

	public NarratorMessageType narratorMessageType { get; private set; }

	public int maxTimesCanShow { get; private set; }

	public int timesHasShown { get; private set; }

	public NarratorMessageInfo(string[] iMessage, NarratorMessageID iNarratorMessageID, NarratorMessageType iNarratorMessageType, int iMaxTimesCanShow, int iTimesHasShown)
	{
		message = iMessage;
		narratorMessageID = iNarratorMessageID;
		narratorMessageType = iNarratorMessageType;
		maxTimesCanShow = iMaxTimesCanShow;
		timesHasShown = iTimesHasShown;
	}

	public string GetMessage()
	{
		return message[(int)GameModel.language];
	}

	public void increaseTimesSeen()
	{
		timesHasShown++;
	}

	public bool canShow()
	{
		return maxTimesCanShow == -1 || timesHasShown < maxTimesCanShow;
	}

	public void SetTimesHasShownBySaveFile(int iTimesHasShown)
	{
		timesHasShown = iTimesHasShown;
	}
}
