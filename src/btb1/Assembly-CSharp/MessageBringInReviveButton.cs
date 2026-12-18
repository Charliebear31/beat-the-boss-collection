public class MessageBringInReviveButton : Message
{
	public bool IsBringIn { get; private set; }

	public MessageBringInReviveButton(bool isBringIn)
	{
		IsBringIn = isBringIn;
		register("MSG_BRING_IN_REVIVE_BUTTON");
	}
}
