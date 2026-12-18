public class MessageInsertStoreItem : Message
{
	public StoreItem storeItem { get; private set; }

	public StoreCategory storeCategory { get; private set; }

	public MessageInsertStoreItem(StoreCategory iStoreCategory, StoreItem iStoreItem)
	{
		storeItem = iStoreItem;
		storeCategory = iStoreCategory;
		register("MSG_INSERT_STORE_ITEM");
	}
}
