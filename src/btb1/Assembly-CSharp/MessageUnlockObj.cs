public class MessageUnlockObj : Message
{
	public int objSet { get; private set; }

	public int objIndex { get; private set; }

	public MessageUnlockObj(int objSet, int objIndex)
	{
		this.objSet = objSet;
		this.objIndex = objIndex;
		register("MSG_UNLOCK_OBJ");
	}
}
