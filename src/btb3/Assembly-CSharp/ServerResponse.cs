using System;
using System.Collections.Generic;
using BestHTTP;
using MiniJSON;
using UnityEngine;

public class ServerResponse
{
	private object data;

	public Dictionary<string, object> Data => DataAs<Dictionary<string, object>>();

	public string Url { get; private set; }

	public bool IsSuccess => IsProcessed && !HasError;

	public bool IsProcessed => StatusCode >= 200 && StatusCode < 300;

	public bool HasError
	{
		get
		{
			if (Data != null)
			{
				return Data.ContainsKey("error");
			}
			return false;
		}
	}

	public int StatusCode { get; private set; }

	public string Message { get; private set; }

	public object Parcel { get; set; }

	public object this[string key]
	{
		get
		{
			if (Data.ContainsKey(key))
			{
				return Data[key];
			}
			return null;
		}
	}

	public ServerResponse(string url, int statusCode, object dataParam, object parcel = null)
	{
		Url = url;
		data = dataParam;
		Parcel = parcel;
		StatusCode = statusCode;
	}

	public T DataAs<T>() where T : class
	{
		if (data == null)
		{
			return (T)null;
		}
		try
		{
			return (T)data;
		}
		catch (InvalidCastException)
		{
			return (T)null;
		}
	}

	public T GetValueOrDefault<T>(string key, T valueIfNotFound = default(T))
	{
		return GHTool.GetValueOrDefault(key, Data, valueIfNotFound);
	}

	public T GetValueOrEmpty<T>(string key) where T : new()
	{
		return GHTool.GetValueOrEmpty<T>(key, Data);
	}

	public Texture2D GetTexture2D(string key)
	{
		Texture2D result = null;
		if (Data != null && Data.ContainsKey(key))
		{
			result = (Texture2D)Data[key];
		}
		return result;
	}

	public override string ToString()
	{
		return $"[ServerResponse <- url: {Url}, data: {Json.Serialize(Data)}, success: {IsSuccess}, error_code: {StatusCode}, error_msg: {Message}, status: {StatusCode}]";
	}

	public bool ContainsKey(string key)
	{
		return Data.ContainsKey(key);
	}

	public static ServerResponse Parse(string url, HTTPResponse response, object parcel = null)
	{
		Dictionary<string, object> dataParam = new Dictionary<string, object>();
		if (response != null && !string.IsNullOrEmpty(response.DataAsText))
		{
			try
			{
				dataParam = Json.Deserialize(response.DataAsText) as Dictionary<string, object>;
			}
			catch
			{
			}
		}
		ServerResponse serverResponse = new ServerResponse(url, 200, dataParam, parcel);
		if (response == null)
		{
			serverResponse.StatusCode = 599;
			serverResponse.Message = "Couldn't connect to server";
		}
		else
		{
			serverResponse.StatusCode = response.StatusCode;
			serverResponse.Message = response.Message;
		}
		return serverResponse;
	}
}
