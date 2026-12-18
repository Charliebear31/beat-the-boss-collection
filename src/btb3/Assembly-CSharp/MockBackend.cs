using System;
using System.Collections.Generic;
using BestHTTP;

public class MockBackend : IBackend
{
	public enum ResponseCondition
	{
		Success,
		Fail
	}

	private delegate object MockServerCall();

	private class MockServerResponse
	{
		public int StatusCode { get; private set; }

		public MockServerCall Callback { get; private set; }

		public MockServerResponse(int statusCode, MockServerCall callback)
		{
			StatusCode = statusCode;
			Callback = callback;
		}
	}

	private ResponseCondition responseCondition;

	private Dictionary<string, MockServerResponse> SUCCESSFUL_RESPONSES = new Dictionary<string, MockServerResponse>
	{
		{
			ConstructUrl("/account/create"),
			new MockServerResponse(200, () => new Dictionary<string, object>
			{
				{ "player_id", "00000000-0000-0000-0000-000000000000" },
				{ "session_token", "00000000-0000-0000-0000-000000000000" },
				{ "player_code", "abcdef" }
			})
		},
		{
			ConstructUrl("/account/sync"),
			new MockServerResponse(200, () => new Dictionary<string, object> { { "session_token", "00000000-0000-0000-0000-000000000000" } })
		},
		{
			ConstructUrl("/time"),
			new MockServerResponse(200, () => new Dictionary<string, object> { 
			{
				"server_time",
				DateTime.UtcNow
			} })
		}
	};

	private Dictionary<string, MockServerResponse> FAILED_RESPONSES = new Dictionary<string, MockServerResponse>();

	public void Call(Action<ServerResponse> callback, string url, Dictionary<string, string> headers = null, HTTPMethods method = HTTPMethods.Get, Dictionary<string, object> data = null, object parcel = null)
	{
		Dictionary<string, MockServerResponse> availableResponses = null;
		switch (responseCondition)
		{
		case ResponseCondition.Success:
			availableResponses = SUCCESSFUL_RESPONSES;
			break;
		case ResponseCondition.Fail:
			availableResponses = FAILED_RESPONSES;
			break;
		}
		MockServerResponse correctResponse = GetCorrectResponse(url, availableResponses);
		ServerResponse obj = new ServerResponse(url, correctResponse?.StatusCode ?? 200, correctResponse?.Callback(), parcel);
		callback?.Invoke(obj);
	}

	private MockServerResponse GetCorrectResponse(string url, Dictionary<string, MockServerResponse> availableResponses)
	{
		MockServerResponse result = null;
		if (availableResponses == null || !availableResponses.ContainsKey(url))
		{
			return result;
		}
		return availableResponses[url];
	}

	private static string ConstructUrl(string endpoint)
	{
		return string.Format("{0}{1}", "https://btb-iap.appspot.com/", endpoint);
	}
}
