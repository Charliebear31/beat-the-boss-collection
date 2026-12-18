using UnityEngine;

public class IAP_Android : MonoBehaviour
{
	private bool HUD_IAPSetted;

	private void Start()
	{
	}

	private void Update()
	{
	}

	public StoreItem ConvertIAPItemToStoreItem(IAPItem iIapItem)
	{
		object @enum = GHUtility.GetEnum(typeof(StoreItem), iIapItem.ToString());
		if (@enum != null)
		{
			return (StoreItem)(int)@enum;
		}
		return StoreItem.Coin1;
	}

	public IAPItem ConvertStoreItemToIAPItem(StoreItem iStoreItem)
	{
		object @enum = GHUtility.GetEnum(typeof(IAPItem), iStoreItem.ToString());
		if (@enum != null)
		{
			return (IAPItem)(int)@enum;
		}
		return IAPItem.Coin1;
	}

	public string PurchaseIAP(StoreItem iStoreItem)
	{
		int num = (int)ConvertStoreItemToIAPItem(iStoreItem);
		return null;
	}

	public string GetIAPCost(StoreItem iStoreItem)
	{
		int num = (int)ConvertStoreItemToIAPItem(iStoreItem);
		return "Need Internet";
	}
}
