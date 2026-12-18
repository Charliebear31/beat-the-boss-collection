using System;
using System.Collections.Generic;
using BestHTTP;

public class ServerBackend : IBackend
{
	public void Call(Action<ServerResponse> callback, string url, Dictionary<string, string> headers = null, HTTPMethods method = HTTPMethods.Get, Dictionary<string, object> data = null, object parcel = null)
	{
		ServerRequest.QuickSend(callback, url, headers, method, data, parcel);
	}
}
