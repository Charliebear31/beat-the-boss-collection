public class Message
{
	public string listenerType;

	public string methodName;

	public void register(string type)
	{
		listenerType = type;
		methodName = "_" + GetType().ToString().Substring(7);
		if (MessageController.instance != null)
		{
			MessageController.instance.Send(this);
		}
	}
}
