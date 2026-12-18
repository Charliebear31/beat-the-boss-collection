using System;
using System.Collections.Generic;
using BestHTTP;

public interface IBackend
{
	void Call(Action<ServerResponse> callback, string url, Dictionary<string, string> headers = null, HTTPMethods method = HTTPMethods.Get, Dictionary<string, object> data = null, object parcel = null);
}
