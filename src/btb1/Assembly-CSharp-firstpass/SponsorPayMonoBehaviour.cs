using SponsorPay;
using UnityEngine;

public class SponsorPayMonoBehaviour : MonoBehaviour
{
	public static SPPlugin PluginInstance;

	private void Awake()
	{
		PluginInstance = new SPPlugin(base.gameObject.name);
		MonoBehaviour.print("CallbackGameObjectName set to " + base.gameObject.name);
	}

	public void OnSPCurrencyDeltaOfCoinsMessageFromSDK(string message)
	{
		MonoBehaviour.print("OnSPCurrencyDeltaOfCoinsMessageFromSDK invoked on C# side");
		PluginInstance.HandleCurrencyDeltaOfCoinsMessageFromSDK(message);
	}

	private void OnSPUnlockItemsStatusMessageFromSDK(string message)
	{
		PluginInstance.HandleUnlockItemsStatusMessageFromSDK(message);
	}

	private void OnSPOfferBannerMessageFromSDK(string message)
	{
		MonoBehaviour.print("OnSPOfferBannerMessageFromSDK invoked");
		PluginInstance.HandleOfferBannerMessageFromSDK(message);
	}
}
