using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

public class Vungle
{
	public enum Consent
	{
		Undefined,
		Accepted,
		Denied
	}

	private const string PLUGIN_VERSION = "6.2.1";

	private const string IOS_SDK_VERSION = "6.2.0";

	private const string WIN_SDK_VERSION = "6.2.0";

	private const string ANDROID_SDK_VERSION = "6.2.15";

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private static Action<string> m_onAdStartedEvent;

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private static Action<string, AdFinishedEventArgs> m_onAdFinishedEvent;

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private static Action<string, bool> m_adPlayableEvent;

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private static Action m_onInitializeEvent;

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private static Action<string> m_onLogEvent;

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private static Action<string, string> m_onPlacementPreparedEvent;

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private static Action<string, string> m_onVungleCreativeEvent;

	public static string VersionInfo
	{
		get
		{
			StringBuilder stringBuilder = new StringBuilder("unity-");
			return stringBuilder.Append("6.2.1").Append("/android-").Append("6.2.15")
				.ToString();
		}
	}

	public static event Action<string> onAdStartedEvent
	{
		add
		{
			Action<string> action = Vungle.m_onAdStartedEvent;
			Action<string> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref Vungle.m_onAdStartedEvent, (Action<string>)Delegate.Combine(action2, value), action);
			}
			while (action != action2);
		}
		remove
		{
			Action<string> action = Vungle.m_onAdStartedEvent;
			Action<string> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref Vungle.m_onAdStartedEvent, (Action<string>)Delegate.Remove(action2, value), action);
			}
			while (action != action2);
		}
	}

	public static event Action<string, AdFinishedEventArgs> onAdFinishedEvent
	{
		add
		{
			Action<string, AdFinishedEventArgs> action = Vungle.m_onAdFinishedEvent;
			Action<string, AdFinishedEventArgs> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref Vungle.m_onAdFinishedEvent, (Action<string, AdFinishedEventArgs>)Delegate.Combine(action2, value), action);
			}
			while (action != action2);
		}
		remove
		{
			Action<string, AdFinishedEventArgs> action = Vungle.m_onAdFinishedEvent;
			Action<string, AdFinishedEventArgs> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref Vungle.m_onAdFinishedEvent, (Action<string, AdFinishedEventArgs>)Delegate.Remove(action2, value), action);
			}
			while (action != action2);
		}
	}

	public static event Action<string, bool> adPlayableEvent
	{
		add
		{
			Action<string, bool> action = Vungle.m_adPlayableEvent;
			Action<string, bool> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref Vungle.m_adPlayableEvent, (Action<string, bool>)Delegate.Combine(action2, value), action);
			}
			while (action != action2);
		}
		remove
		{
			Action<string, bool> action = Vungle.m_adPlayableEvent;
			Action<string, bool> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref Vungle.m_adPlayableEvent, (Action<string, bool>)Delegate.Remove(action2, value), action);
			}
			while (action != action2);
		}
	}

	public static event Action onInitializeEvent
	{
		add
		{
			Action action = Vungle.m_onInitializeEvent;
			Action action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref Vungle.m_onInitializeEvent, (Action)Delegate.Combine(action2, value), action);
			}
			while (action != action2);
		}
		remove
		{
			Action action = Vungle.m_onInitializeEvent;
			Action action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref Vungle.m_onInitializeEvent, (Action)Delegate.Remove(action2, value), action);
			}
			while (action != action2);
		}
	}

	public static event Action<string> onLogEvent
	{
		add
		{
			Action<string> action = Vungle.m_onLogEvent;
			Action<string> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref Vungle.m_onLogEvent, (Action<string>)Delegate.Combine(action2, value), action);
			}
			while (action != action2);
		}
		remove
		{
			Action<string> action = Vungle.m_onLogEvent;
			Action<string> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref Vungle.m_onLogEvent, (Action<string>)Delegate.Remove(action2, value), action);
			}
			while (action != action2);
		}
	}

	public static event Action<string, string> onPlacementPreparedEvent
	{
		add
		{
			Action<string, string> action = Vungle.m_onPlacementPreparedEvent;
			Action<string, string> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref Vungle.m_onPlacementPreparedEvent, (Action<string, string>)Delegate.Combine(action2, value), action);
			}
			while (action != action2);
		}
		remove
		{
			Action<string, string> action = Vungle.m_onPlacementPreparedEvent;
			Action<string, string> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref Vungle.m_onPlacementPreparedEvent, (Action<string, string>)Delegate.Remove(action2, value), action);
			}
			while (action != action2);
		}
	}

	public static event Action<string, string> onVungleCreativeEvent
	{
		add
		{
			Action<string, string> action = Vungle.m_onVungleCreativeEvent;
			Action<string, string> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref Vungle.m_onVungleCreativeEvent, (Action<string, string>)Delegate.Combine(action2, value), action);
			}
			while (action != action2);
		}
		remove
		{
			Action<string, string> action = Vungle.m_onVungleCreativeEvent;
			Action<string, string> action2;
			do
			{
				action2 = action;
				action = Interlocked.CompareExchange(ref Vungle.m_onVungleCreativeEvent, (Action<string, string>)Delegate.Remove(action2, value), action);
			}
			while (action != action2);
		}
	}

	static Vungle()
	{
		VungleManager.OnAdStartEvent += adStarted;
		VungleManager.OnAdFinishedEvent += adFinished;
		VungleManager.OnAdPlayableEvent += adPlayable;
		VungleManager.OnSDKLogEvent += onLog;
		VungleManager.OnSDKInitializeEvent += onInitialize;
		VungleManager.OnPlacementPreparedEvent += onPlacementPrepared;
		VungleManager.OnVungleCreativeEvent += onVungleCreative;
	}

	private static void adStarted(string placementID)
	{
		if (Vungle.onAdStartedEvent != null)
		{
			Vungle.onAdStartedEvent(placementID);
		}
	}

	private static void adPlayable(string placementID, bool playable)
	{
		if (Vungle.adPlayableEvent != null)
		{
			Vungle.adPlayableEvent(placementID, playable);
		}
	}

	private static void onLog(string log)
	{
		if (Vungle.onLogEvent != null)
		{
			Vungle.onLogEvent(log);
		}
	}

	private static void onPlacementPrepared(string placementID, string bidToken)
	{
		if (Vungle.onPlacementPreparedEvent != null)
		{
			Vungle.onPlacementPreparedEvent(placementID, bidToken);
		}
	}

	private static void onVungleCreative(string placementID, string creativeID)
	{
		if (Vungle.onVungleCreativeEvent != null)
		{
			Vungle.onVungleCreativeEvent(placementID, creativeID);
		}
	}

	private static void adFinished(string placementID, AdFinishedEventArgs args)
	{
		if (Vungle.onAdFinishedEvent != null)
		{
			Vungle.onAdFinishedEvent(placementID, args);
		}
	}

	private static void onInitialize()
	{
		if (Vungle.onInitializeEvent != null)
		{
			Vungle.onInitializeEvent();
		}
	}

	public static void init(string appId, string[] placements)
	{
		VungleAndroid.init(appId, placements, "6.2.1");
	}

	public static void init(string appId, string[] placements, bool initHeaderBiddingDelegate)
	{
		VungleAndroid.init(appId, placements, "6.2.1");
	}

	public static void setSoundEnabled(bool isEnabled)
	{
		VungleAndroid.setSoundEnabled(isEnabled);
	}

	public static bool isAdvertAvailable(string placementID)
	{
		return VungleAndroid.isVideoAvailable(placementID);
	}

	public static void loadAd(string placementID)
	{
		VungleAndroid.loadAd(placementID);
	}

	public static bool closeAd(string placementID)
	{
		return VungleAndroid.closeAd(placementID);
	}

	public static void playAd(string placementID)
	{
		VungleAndroid.playAd(placementID);
	}

	public static void playAd(Dictionary<string, object> options, string placementID)
	{
		if (options == null)
		{
			options = new Dictionary<string, object>();
		}
		VungleAndroid.playAd(options, placementID);
	}

	public static void updateConsentStatus(Consent consent)
	{
		VungleAndroid.updateConsentStatus(consent);
	}

	public static Consent getConsentStatus()
	{
		return VungleAndroid.getConsentStatus();
	}

	public static void clearSleep()
	{
	}

	public static void setEndPoint(string endPoint)
	{
	}

	public static void setLogEnable(bool enable)
	{
	}

	public static string getEndPoint()
	{
		return string.Empty;
	}

	public static void onResume()
	{
		VungleAndroid.onResume();
	}

	public static void onPause()
	{
		VungleAndroid.onPause();
	}
}
