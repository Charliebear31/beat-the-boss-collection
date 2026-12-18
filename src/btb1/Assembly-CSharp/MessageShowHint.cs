public class MessageShowHint : Message
{
	public int hintID;

	public string hintString;

	public TutorialType tutorialType;

	public MessageShowHint(int iHintID, TutorialType iTutorialType)
	{
		hintID = iHintID;
		hintString = string.Empty;
		tutorialType = iTutorialType;
		register("MSG_SHOW_HINT");
	}

	public MessageShowHint(string iHintString, TutorialType iTutorialType)
	{
		hintID = -1;
		hintString = iHintString;
		tutorialType = iTutorialType;
		register("MSG_SHOW_HINT");
	}
}
