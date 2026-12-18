using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using MiniJSONV;
using UnityEngine;

public class VungleManager : MonoBehaviour
{
	private static AdFinishedEventArgs adWinFinishedEventArgs;

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private static Action<string> m_OnAdStartEvent;

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private static Action<string, bool> m_OnAdPlayableEvent;

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private static Action<string> m_OnSDKLogEvent;

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private static Action<string, string> m_OnPlacementPreparedEvent;

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private static Action<string, string> m_OnVungleCreativeEvent;

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private static Action<string, AdFinishedEventArgs> m_OnAdFinishedEvent;

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private static Action m_OnSDKInitializeEvent;

	public static event Action<string> OnAdStartEvent
	{
		add
		{
			Action<string> action = VungleManager.m_OnAdStartEvent;
			Action<string> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref VungleManager.m_OnAdStartEvent, (Action<string>)Delegate.Combine(action2, value), action);
			}
			while (action != action2);
		}
		remove
		{
			Action<string> action = VungleManager.m_OnAdStartEvent;
			Action<string> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref VungleManager.m_OnAdStartEvent, (Action<string>)Delegate.Remove(action2, value), action);
			}
			while (action != action2);
		}
	}

	public static event Action<string, bool> OnAdPlayableEvent
	{
		add
		{
			Action<string, bool> action = VungleManager.m_OnAdPlayableEvent;
			Action<string, bool> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref VungleManager.m_OnAdPlayableEvent, (Action<string, bool>)Delegate.Combine(action2, value), action);
			}
			while (action != action2);
		}
		remove
		{
			Action<string, bool> action = VungleManager.m_OnAdPlayableEvent;
			Action<string, bool> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref VungleManager.m_OnAdPlayableEvent, (Action<string, bool>)Delegate.Remove(action2, value), action);
			}
			while (action != action2);
		}
	}

	public static event Action<string> OnSDKLogEvent
	{
		add
		{
			Action<string> action = VungleManager.m_OnSDKLogEvent;
			Action<string> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref VungleManager.m_OnSDKLogEvent, (Action<string>)Delegate.Combine(action2, value), action);
			}
			while (action != action2);
		}
		remove
		{
			Action<string> action = VungleManager.m_OnSDKLogEvent;
			Action<string> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref VungleManager.m_OnSDKLogEvent, (Action<string>)Delegate.Remove(action2, value), action);
			}
			while (action != action2);
		}
	}

	public static event Action<string, string> OnPlacementPreparedEvent
	{
		add
		{
			Action<string, string> action = VungleManager.m_OnPlacementPreparedEvent;
			Action<string, string> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref VungleManager.m_OnPlacementPreparedEvent, (Action<string, string>)Delegate.Combine(action2, value), action);
			}
			while (action != action2);
		}
		remove
		{
			Action<string, string> action = VungleManager.m_OnPlacementPreparedEvent;
			Action<string, string> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref VungleManager.m_OnPlacementPreparedEvent, (Action<string, string>)Delegate.Remove(action2, value), action);
			}
			while (action != action2);
		}
	}

	public static event Action<string, string> OnVungleCreativeEvent
	{
		add
		{
			Action<string, string> action = VungleManager.m_OnVungleCreativeEvent;
			Action<string, string> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref VungleManager.m_OnVungleCreativeEvent, (Action<string, string>)Delegate.Combine(action2, value), action);
			}
			while (action != action2);
		}
		remove
		{
			Action<string, string> action = VungleManager.m_OnVungleCreativeEvent;
			Action<string, string> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref VungleManager.m_OnVungleCreativeEvent, (Action<string, string>)Delegate.Remove(action2, value), action);
			}
			while (action != action2);
		}
	}

	public static event Action<string, AdFinishedEventArgs> OnAdFinishedEvent
	{
		add
		{
			Action<string, AdFinishedEventArgs> action = VungleManager.m_OnAdFinishedEvent;
			Action<string, AdFinishedEventArgs> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref VungleManager.m_OnAdFinishedEvent, (Action<string, AdFinishedEventArgs>)Delegate.Combine(action2, value), action);
			}
			while (action != action2);
		}
		remove
		{
			Action<string, AdFinishedEventArgs> action = VungleManager.m_OnAdFinishedEvent;
			Action<string, AdFinishedEventArgs> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref VungleManager.m_OnAdFinishedEvent, (Action<string, AdFinishedEventArgs>)Delegate.Remove(action2, value), action);
			}
			while (action != action2);
		}
	}

	public static event Action OnSDKInitializeEvent
	{
		add
		{
			Action action = VungleManager.m_OnSDKInitializeEvent;
			Action action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref VungleManager.m_OnSDKInitializeEvent, (Action)Delegate.Combine(action2, value), action);
			}
			while (action != action2);
		}
		remove
		{
			Action action = VungleManager.m_OnSDKInitializeEvent;
			Action action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref VungleManager.m_OnSDKInitializeEvent, (Action)Delegate.Remove(action2, value), action);
			}
			while (action != action2);
		}
	}

	static VungleManager()
	{
		try
		{
			GameObject gameObject = new GameObject("VungleManager");
			gameObject.AddComponent<VungleManager>();
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
		}
		catch (UnityException)
		{
			Debug.LogWarning("It looks like you have the VungleManager on a GameObject in your scene. Please remove the script from your scene.");
		}
	}

	public static void noop()
	{
	}

	public static void onEvent(string e, string arg)
	{
		if (e == "OnAdStart")
		{
			VungleManager.OnAdStartEvent(arg);
		}
		if (e == "OnAdEnd")
		{
			adWinFinishedEventArgs = new AdFinishedEventArgs();
			string[] array = arg.Split(':');
			adWinFinishedEventArgs.WasCallToActionClicked = "1".Equals(array[0]);
			adWinFinishedEventArgs.IsCompletedView = bool.Parse(array[2]);
			adWinFinishedEventArgs.TimeWatched = double.Parse(array[3]) / 1000.0;
			VungleManager.OnAdFinishedEvent(array[1], adWinFinishedEventArgs);
		}
		if (e == "OnAdPlayableChanged")
		{
			string[] array2 = arg.Split(':');
			VungleManager.OnAdPlayableEvent(array2[1], "1".Equals(array2[0]));
		}
		if (e == "Diagnostic")
		{
			VungleManager.OnSDKLogEvent(arg);
		}
		if (e == "OnInitCompleted" && "1".Equals(arg))
		{
			VungleManager.OnSDKInitializeEvent();
		}
	}

	private void OnAdStart(string placementID)
	{
		VungleManager.OnAdStartEvent(placementID);
	}

	private void OnAdPlayable(string param)
	{
		Dictionary<string, object> dictionary = (Dictionary<string, object>)Json.Deserialize(param);
		bool arg = extractBoolValue(dictionary, "isAdAvailable");
		string arg2 = dictionary["placementID"].ToString();
		VungleManager.OnAdPlayableEvent(arg2, arg);
	}

	private void OnVideoView(string param)
	{
	}

	private void OnSDKLog(string log)
	{
		VungleManager.OnSDKLogEvent(log);
	}

	private void OnPlacementPrepared(string param)
	{
		Dictionary<string, object> dictionary = (Dictionary<string, object>)Json.Deserialize(param);
		string arg = dictionary["placementID"].ToString();
		string arg2 = dictionary["bidToken"].ToString();
		VungleManager.OnPlacementPreparedEvent(arg, arg2);
	}

	private void OnVungleCreative(string param)
	{
		Dictionary<string, object> dictionary = (Dictionary<string, object>)Json.Deserialize(param);
		string arg = dictionary["placementID"].ToString();
		string arg2 = dictionary["creativeID"].ToString();
		VungleManager.OnVungleCreativeEvent(arg, arg2);
	}

	private void OnInitialize(string empty)
	{
		VungleManager.OnSDKInitializeEvent();
	}

	private void OnAdEnd(string param)
	{
		AdFinishedEventArgs adFinishedEventArgs = new AdFinishedEventArgs();
		Dictionary<string, object> dictionary = (Dictionary<string, object>)Json.Deserialize(param);
		adFinishedEventArgs.WasCallToActionClicked = extractBoolValue(dictionary, "wasCallToActionClicked");
		adFinishedEventArgs.IsCompletedView = extractBoolValue(dictionary, "wasSuccessFulView");
		adFinishedEventArgs.TimeWatched = 0.0;
		VungleManager.OnAdFinishedEvent(dictionary["placementID"].ToString(), adFinishedEventArgs);
	}

	private bool extractBoolValue(string json, string key)
	{
		Dictionary<string, object> attrs = (Dictionary<string, object>)Json.Deserialize(json);
		return extractBoolValue(attrs, key);
	}

	private bool extractBoolValue(Dictionary<string, object> attrs, string key)
	{
		return bool.Parse(attrs[key].ToString());
	}
}
