public class MessageShowWeaponPack : Message
{
	public StoreItem storeItem;

	public MessageShowWeaponPack(StoreItem iStoreItem)
	{
		storeItem = iStoreItem;
		register("MSG_SHOW_WEAPON_PACK");
	}
}
