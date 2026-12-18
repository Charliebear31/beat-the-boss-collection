public class StoreItemRecord
{
	public StoreItem storeItem;

	public StoreCategory storeCategory;

	public string[] displayName = new string[GHConst.LANGUAGE_COUNT];

	public string[] description = new string[GHConst.LANGUAGE_COUNT];

	public string descriptionUsage;

	public bool isConsumable;

	public float costCoins;

	public float costRealMoney;
}
