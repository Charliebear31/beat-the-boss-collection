using System;
using System.Collections.Generic;
using System.Text;
using BestHTTP;
using MiniJSON;
using UnityEngine;

public class ServerRequest
{
	private Dictionary<string, string> headers;

	private Dictionary<string, object> data;

	private string url;

	private HTTPMethods method;

	private HTTPRequest request;

	public string Url => url;

	public HTTPMethods Method => method;

	public ServerRequest(string url, Dictionary<string, string> headers = null, HTTPMethods method = HTTPMethods.Get, Dictionary<string, object> data = null)
	{
		this.url = url;
		this.data = data;
		this.method = method;
		this.headers = headers;
	}

	public static ServerRequest QuickSend(Action<ServerResponse> requestFinishedCallback, string endpoint, Dictionary<string, string> headers = null, HTTPMethods method = HTTPMethods.Get, Dictionary<string, object> data = null, object parcel = null)
	{
		ServerRequest serverRequest = new ServerRequest(endpoint, headers, method, data);
		serverRequest.Send(requestFinishedCallback, parcel);
		return serverRequest;
	}

	public void SetData(string key, object value)
	{
		if (data == null)
		{
			data = new Dictionary<string, object>();
		}
		data[key] = value;
	}

	public void Send(Action<ServerResponse> requestFinishedCallback, object parcel = null)
	{
		request = new HTTPRequest(new Uri(url), method, delegate(HTTPRequest origRequest, HTTPResponse response)
		{
			ServerResponse obj = ServerResponse.Parse(url, response, parcel);
			if (requestFinishedCallback != null)
			{
				requestFinishedCallback(obj);
			}
		});
		byte[] bytes = Encoding.UTF8.GetBytes(Json.Serialize(data));
		if (request.MethodType == HTTPMethods.Post)
		{
			request.SetHeader("content-type", "application/json; charset=UTF-8");
			request.RawData = bytes;
		}
		if (headers != null)
		{
			List<string> list = new List<string>(headers.Keys);
			for (int i = 0; i < list.Count; i++)
			{
				request.AddHeader(list[i], headers[list[i]]);
			}
		}
		request.Send();
		Debug.Log(this);
	}
}
