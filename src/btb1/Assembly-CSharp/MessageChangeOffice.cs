public class MessageChangeOffice : Message
{
	public StoreItem storeItem;

	public MessageChangeOffice(StoreItem iStoreItem)
	{
		storeItem = iStoreItem;
		register("MSG_CHANGE_OFFICE");
	}
}
