using System;
using System.Collections.Generic;
using BestHTTP;

public class ServerAPI
{
	public static class IAP
	{
		public static void VerifyPurchase(string store, string receipt, string transactionID, string signature, object parcel, Action<ServerResponse> callback)
		{
			Dictionary<string, object> dictionary = new Dictionary<string, object>();
			dictionary.Add("store", store);
			dictionary.Add("receipt", receipt);
			dictionary.Add("bundle_id", IAPController.GetPackageName());
			if (!string.IsNullOrEmpty(transactionID))
			{
				dictionary.Add("transaction_id", transactionID);
			}
			if (!string.IsNullOrEmpty(signature))
			{
				dictionary.Add("signature", signature);
			}
			CallEndpoint(callback, "/validate_receipt", HTTPMethods.Post, dictionary, parcel);
		}
	}

	private static IBackend backend = new ServerBackend();

	public const string SERVER_URL = "https://btb-iap.appspot.com/";

	public static IBackend CurrentBackend => backend;

	public static void ChangeProvider(IBackend newBackend)
	{
		backend = newBackend;
	}

	private static void CallEndpoint(Action<ServerResponse> callback, string endpoint, HTTPMethods method = HTTPMethods.Get, Dictionary<string, object> data = null, object parcel = null, bool useInventoryManager = true)
	{
		string url = string.Format("{0}{1}", "https://btb-iap.appspot.com/", endpoint);
		callback = (Action<ServerResponse>)Delegate.Combine(callback, (Action<ServerResponse>)delegate(ServerResponse response)
		{
			if (!response.IsSuccess)
			{
				HandleGlobalErrors(response.StatusCode);
			}
		});
		backend.Call(callback, url, GetHeaders(), method, data, parcel);
	}

	private static void HandleGlobalErrors(int errorCode)
	{
	}

	private static Dictionary<string, string> GetHeaders(Dictionary<string, string> extra = null)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		dictionary.Add("device_type", GameModel.deviceType.ToString().ToLower());
		dictionary.Add("version", GameModel.appVersion);
		return dictionary;
	}

	public static void DummyResponse(Dictionary<string, object> inputData, object responseData, Action<ServerResponse> callback, object sender = null)
	{
		ServerResponse serverResponse = new ServerResponse(string.Empty, 200, responseData);
		serverResponse.Parcel = sender;
		ServerResponse obj = serverResponse;
		callback?.Invoke(obj);
	}
}
