using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using BestHTTP.Extensions;

namespace BestHTTP.ServerSentEvents;

public class EventSource : IHeartbeat
{
	private States _state;

	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	[CompilerGenerated]
	private OnGeneralEventDelegate m_OnOpen;

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private OnMessageDelegate m_OnMessage;

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private OnErrorDelegate m_OnError;

	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	[CompilerGenerated]
	private OnRetryDelegate m_OnRetry;

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private OnGeneralEventDelegate m_OnClosed;

	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	[CompilerGenerated]
	private OnStateChangedDelegate m_OnStateChanged;

	private Dictionary<string, OnEventDelegate> EventTable;

	private byte RetryCount;

	private DateTime RetryCalled;

	public Uri Uri { get; private set; }

	public States State
	{
		get
		{
			return _state;
		}
		private set
		{
			States state = _state;
			_state = value;
			if (this.OnStateChanged != null)
			{
				try
				{
					this.OnStateChanged(this, state, _state);
				}
				catch (Exception ex)
				{
					HTTPManager.Logger.Exception("EventSource", "OnStateChanged", ex);
				}
			}
		}
	}

	public TimeSpan ReconnectionTime { get; set; }

	public string LastEventId { get; private set; }

	public HTTPRequest InternalRequest { get; private set; }

	public event OnGeneralEventDelegate OnOpen
	{
		add
		{
			OnGeneralEventDelegate onGeneralEventDelegate = this.m_OnOpen;
			OnGeneralEventDelegate onGeneralEventDelegate2;
			do
			{
				onGeneralEventDelegate2 = onGeneralEventDelegate;
				onGeneralEventDelegate = Interlocked.CompareExchange(ref this.m_OnOpen, (OnGeneralEventDelegate)Delegate.Combine(onGeneralEventDelegate2, value), onGeneralEventDelegate);
			}
			while (onGeneralEventDelegate != onGeneralEventDelegate2);
		}
		remove
		{
			OnGeneralEventDelegate onGeneralEventDelegate = this.m_OnOpen;
			OnGeneralEventDelegate onGeneralEventDelegate2;
			do
			{
				onGeneralEventDelegate2 = onGeneralEventDelegate;
				onGeneralEventDelegate = Interlocked.CompareExchange(ref this.m_OnOpen, (OnGeneralEventDelegate)Delegate.Remove(onGeneralEventDelegate2, value), onGeneralEventDelegate);
			}
			while (onGeneralEventDelegate != onGeneralEventDelegate2);
		}
	}

	public event OnMessageDelegate OnMessage
	{
		add
		{
			OnMessageDelegate onMessageDelegate = this.m_OnMessage;
			OnMessageDelegate onMessageDelegate2;
			do
			{
				onMessageDelegate2 = onMessageDelegate;
				onMessageDelegate = Interlocked.CompareExchange(ref this.m_OnMessage, (OnMessageDelegate)Delegate.Combine(onMessageDelegate2, value), onMessageDelegate);
			}
			while (onMessageDelegate != onMessageDelegate2);
		}
		remove
		{
			OnMessageDelegate onMessageDelegate = this.m_OnMessage;
			OnMessageDelegate onMessageDelegate2;
			do
			{
				onMessageDelegate2 = onMessageDelegate;
				onMessageDelegate = Interlocked.CompareExchange(ref this.m_OnMessage, (OnMessageDelegate)Delegate.Remove(onMessageDelegate2, value), onMessageDelegate);
			}
			while (onMessageDelegate != onMessageDelegate2);
		}
	}

	public event OnErrorDelegate OnError
	{
		add
		{
			OnErrorDelegate onErrorDelegate = this.m_OnError;
			OnErrorDelegate onErrorDelegate2;
			do
			{
				onErrorDelegate2 = onErrorDelegate;
				onErrorDelegate = Interlocked.CompareExchange(ref this.m_OnError, (OnErrorDelegate)Delegate.Combine(onErrorDelegate2, value), onErrorDelegate);
			}
			while (onErrorDelegate != onErrorDelegate2);
		}
		remove
		{
			OnErrorDelegate onErrorDelegate = this.m_OnError;
			OnErrorDelegate onErrorDelegate2;
			do
			{
				onErrorDelegate2 = onErrorDelegate;
				onErrorDelegate = Interlocked.CompareExchange(ref this.m_OnError, (OnErrorDelegate)Delegate.Remove(onErrorDelegate2, value), onErrorDelegate);
			}
			while (onErrorDelegate != onErrorDelegate2);
		}
	}

	public event OnRetryDelegate OnRetry
	{
		add
		{
			OnRetryDelegate onRetryDelegate = this.m_OnRetry;
			OnRetryDelegate onRetryDelegate2;
			do
			{
				onRetryDelegate2 = onRetryDelegate;
				onRetryDelegate = Interlocked.CompareExchange(ref this.m_OnRetry, (OnRetryDelegate)Delegate.Combine(onRetryDelegate2, value), onRetryDelegate);
			}
			while (onRetryDelegate != onRetryDelegate2);
		}
		remove
		{
			OnRetryDelegate onRetryDelegate = this.m_OnRetry;
			OnRetryDelegate onRetryDelegate2;
			do
			{
				onRetryDelegate2 = onRetryDelegate;
				onRetryDelegate = Interlocked.CompareExchange(ref this.m_OnRetry, (OnRetryDelegate)Delegate.Remove(onRetryDelegate2, value), onRetryDelegate);
			}
			while (onRetryDelegate != onRetryDelegate2);
		}
	}

	public event OnGeneralEventDelegate OnClosed
	{
		add
		{
			OnGeneralEventDelegate onGeneralEventDelegate = this.m_OnClosed;
			OnGeneralEventDelegate onGeneralEventDelegate2;
			do
			{
				onGeneralEventDelegate2 = onGeneralEventDelegate;
				onGeneralEventDelegate = Interlocked.CompareExchange(ref this.m_OnClosed, (OnGeneralEventDelegate)Delegate.Combine(onGeneralEventDelegate2, value), onGeneralEventDelegate);
			}
			while (onGeneralEventDelegate != onGeneralEventDelegate2);
		}
		remove
		{
			OnGeneralEventDelegate onGeneralEventDelegate = this.m_OnClosed;
			OnGeneralEventDelegate onGeneralEventDelegate2;
			do
			{
				onGeneralEventDelegate2 = onGeneralEventDelegate;
				onGeneralEventDelegate = Interlocked.CompareExchange(ref this.m_OnClosed, (OnGeneralEventDelegate)Delegate.Remove(onGeneralEventDelegate2, value), onGeneralEventDelegate);
			}
			while (onGeneralEventDelegate != onGeneralEventDelegate2);
		}
	}

	public event OnStateChangedDelegate OnStateChanged
	{
		add
		{
			OnStateChangedDelegate onStateChangedDelegate = this.m_OnStateChanged;
			OnStateChangedDelegate onStateChangedDelegate2;
			do
			{
				onStateChangedDelegate2 = onStateChangedDelegate;
				onStateChangedDelegate = Interlocked.CompareExchange(ref this.m_OnStateChanged, (OnStateChangedDelegate)Delegate.Combine(onStateChangedDelegate2, value), onStateChangedDelegate);
			}
			while (onStateChangedDelegate != onStateChangedDelegate2);
		}
		remove
		{
			OnStateChangedDelegate onStateChangedDelegate = this.m_OnStateChanged;
			OnStateChangedDelegate onStateChangedDelegate2;
			do
			{
				onStateChangedDelegate2 = onStateChangedDelegate;
				onStateChangedDelegate = Interlocked.CompareExchange(ref this.m_OnStateChanged, (OnStateChangedDelegate)Delegate.Remove(onStateChangedDelegate2, value), onStateChangedDelegate);
			}
			while (onStateChangedDelegate != onStateChangedDelegate2);
		}
	}

	public EventSource(Uri uri)
	{
		Uri = uri;
		ReconnectionTime = TimeSpan.FromMilliseconds(2000.0);
		InternalRequest = new HTTPRequest(Uri, HTTPMethods.Get, isKeepAlive: true, disableCache: true, OnRequestFinished);
		InternalRequest.SetHeader("Accept", "text/event-stream");
		InternalRequest.SetHeader("Cache-Control", "no-cache");
		InternalRequest.SetHeader("Accept-Encoding", "identity");
		InternalRequest.ProtocolHandler = SupportedProtocols.ServerSentEvents;
		InternalRequest.OnUpgraded = OnUpgraded;
		InternalRequest.DisableRetry = true;
	}

	public void Open()
	{
		if (State == States.Initial || State == States.Retrying || State == States.Closed)
		{
			State = States.Connecting;
			if (!string.IsNullOrEmpty(LastEventId))
			{
				InternalRequest.SetHeader("Last-Event-ID", LastEventId);
			}
			InternalRequest.Send();
		}
	}

	public void Close()
	{
		if (State != States.Closing && State != States.Closed)
		{
			State = States.Closing;
			if (InternalRequest != null)
			{
				InternalRequest.Abort();
			}
			else
			{
				State = States.Closed;
			}
		}
	}

	public void On(string eventName, OnEventDelegate action)
	{
		if (EventTable == null)
		{
			EventTable = new Dictionary<string, OnEventDelegate>();
		}
		EventTable[eventName] = action;
	}

	public void Off(string eventName)
	{
		if (eventName != null && EventTable != null)
		{
			EventTable.Remove(eventName);
		}
	}

	private void CallOnError(string error, string msg)
	{
		if (this.OnError != null)
		{
			try
			{
				this.OnError(this, error);
			}
			catch (Exception ex)
			{
				HTTPManager.Logger.Exception("EventSource", msg + " - OnError", ex);
			}
		}
	}

	private bool CallOnRetry()
	{
		if (this.OnRetry != null)
		{
			try
			{
				return this.OnRetry(this);
			}
			catch (Exception ex)
			{
				HTTPManager.Logger.Exception("EventSource", "CallOnRetry", ex);
			}
		}
		return true;
	}

	private void SetClosed(string msg)
	{
		State = States.Closed;
		if (this.OnClosed != null)
		{
			try
			{
				this.OnClosed(this);
			}
			catch (Exception ex)
			{
				HTTPManager.Logger.Exception("EventSource", msg + " - OnClosed", ex);
			}
		}
	}

	private void Retry()
	{
		if (RetryCount > 0 || !CallOnRetry())
		{
			SetClosed("Retry");
			return;
		}
		RetryCount++;
		RetryCalled = DateTime.UtcNow;
		HTTPManager.Heartbeats.Subscribe(this);
		State = States.Retrying;
	}

	private void OnUpgraded(HTTPRequest originalRequest, HTTPResponse response)
	{
		if (!(response is EventSourceResponse eventSourceResponse))
		{
			CallOnError("Not an EventSourceResponse!", "OnUpgraded");
			return;
		}
		if (this.OnOpen != null)
		{
			try
			{
				this.OnOpen(this);
			}
			catch (Exception ex)
			{
				HTTPManager.Logger.Exception("EventSource", "OnOpen", ex);
			}
		}
		eventSourceResponse.OnMessage = (Action<EventSourceResponse, Message>)Delegate.Combine(eventSourceResponse.OnMessage, new Action<EventSourceResponse, Message>(OnMessageReceived));
		eventSourceResponse.StartReceive();
		RetryCount = 0;
		State = States.Open;
	}

	private void OnRequestFinished(HTTPRequest req, HTTPResponse resp)
	{
		if (State == States.Closed)
		{
			return;
		}
		if (State == States.Closing || req.State == HTTPRequestStates.Aborted)
		{
			SetClosed("OnRequestFinished");
			return;
		}
		string text = string.Empty;
		bool flag = true;
		switch (req.State)
		{
		case HTTPRequestStates.Processing:
			flag = !resp.HasHeader("content-length");
			break;
		case HTTPRequestStates.Finished:
			if (resp.StatusCode == 200 && !resp.HasHeaderWithValue("content-type", "text/event-stream"))
			{
				text = "No Content-Type header with value 'text/event-stream' present.";
				flag = false;
			}
			if (flag && resp.StatusCode != 500 && resp.StatusCode != 502 && resp.StatusCode != 503 && resp.StatusCode != 504)
			{
				flag = false;
				text = $"Request Finished Successfully, but the server sent an error. Status Code: {resp.StatusCode}-{resp.Message} Message: {resp.DataAsText}";
			}
			break;
		case HTTPRequestStates.Error:
			text = "Request Finished with Error! " + ((req.Exception == null) ? "No Exception" : (req.Exception.Message + "\n" + req.Exception.StackTrace));
			break;
		case HTTPRequestStates.Aborted:
			text = "OnRequestFinished - Aborted without request. EventSource's State: " + State;
			break;
		case HTTPRequestStates.ConnectionTimedOut:
			text = "Connection Timed Out!";
			break;
		case HTTPRequestStates.TimedOut:
			text = "Processing the request Timed Out!";
			break;
		}
		if (State < States.Closing)
		{
			if (!string.IsNullOrEmpty(text))
			{
				CallOnError(text, "OnRequestFinished");
			}
			if (flag)
			{
				Retry();
			}
			else
			{
				SetClosed("OnRequestFinished");
			}
		}
		else
		{
			SetClosed("OnRequestFinished");
		}
	}

	private void OnMessageReceived(EventSourceResponse resp, Message message)
	{
		if (State >= States.Closing)
		{
			return;
		}
		if (message.Id != null)
		{
			LastEventId = message.Id;
		}
		if (message.Retry.TotalMilliseconds > 0.0)
		{
			ReconnectionTime = message.Retry;
		}
		if (string.IsNullOrEmpty(message.Data))
		{
			return;
		}
		if (this.OnMessage != null)
		{
			try
			{
				this.OnMessage(this, message);
			}
			catch (Exception ex)
			{
				HTTPManager.Logger.Exception("EventSource", "OnMessageReceived - OnMessage", ex);
			}
		}
		if (EventTable == null || string.IsNullOrEmpty(message.Event) || !EventTable.TryGetValue(message.Event, out var value) || value == null)
		{
			return;
		}
		try
		{
			value(this, message);
		}
		catch (Exception ex2)
		{
			HTTPManager.Logger.Exception("EventSource", "OnMessageReceived - action", ex2);
		}
	}

	void IHeartbeat.OnHeartbeatUpdate(TimeSpan dif)
	{
		if (State != States.Retrying)
		{
			HTTPManager.Heartbeats.Unsubscribe(this);
		}
		else if (DateTime.UtcNow - RetryCalled >= ReconnectionTime)
		{
			Open();
			if (State != States.Connecting)
			{
				SetClosed("OnHeartbeatUpdate");
			}
			HTTPManager.Heartbeats.Unsubscribe(this);
		}
	}
}
