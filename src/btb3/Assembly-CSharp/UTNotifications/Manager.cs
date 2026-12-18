using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using UnityEngine;

namespace UTNotifications;

public abstract class Manager : MonoBehaviour
{
	public delegate void OnSendRegistrationIdHandler(string providerName, string registrationId);

	public delegate void OnNotificationClickedHandler(ReceivedNotification notification);

	public delegate void OnNotificationsReceivedHandler(IList<ReceivedNotification> receivedNotifications);

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private OnSendRegistrationIdHandler m_OnSendRegistrationId;

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private OnNotificationClickedHandler m_OnNotificationClicked;

	[CompilerGenerated]
	[DebuggerBrowsable(DebuggerBrowsableState.Never)]
	private OnNotificationsReceivedHandler m_OnNotificationsReceived;

	protected bool m_initialized;

	private static Manager m_instance;

	public static Manager Instance
	{
		get
		{
			InstanceRequired();
			return m_instance;
		}
	}

	public event OnSendRegistrationIdHandler OnSendRegistrationId
	{
		add
		{
			OnSendRegistrationIdHandler onSendRegistrationIdHandler = this.m_OnSendRegistrationId;
			OnSendRegistrationIdHandler onSendRegistrationIdHandler2;
			do
			{
				onSendRegistrationIdHandler2 = onSendRegistrationIdHandler;
				onSendRegistrationIdHandler = Interlocked.CompareExchange(ref this.m_OnSendRegistrationId, (OnSendRegistrationIdHandler)Delegate.Combine(onSendRegistrationIdHandler2, value), onSendRegistrationIdHandler);
			}
			while (onSendRegistrationIdHandler != onSendRegistrationIdHandler2);
		}
		remove
		{
			OnSendRegistrationIdHandler onSendRegistrationIdHandler = this.m_OnSendRegistrationId;
			OnSendRegistrationIdHandler onSendRegistrationIdHandler2;
			do
			{
				onSendRegistrationIdHandler2 = onSendRegistrationIdHandler;
				onSendRegistrationIdHandler = Interlocked.CompareExchange(ref this.m_OnSendRegistrationId, (OnSendRegistrationIdHandler)Delegate.Remove(onSendRegistrationIdHandler2, value), onSendRegistrationIdHandler);
			}
			while (onSendRegistrationIdHandler != onSendRegistrationIdHandler2);
		}
	}

	public event OnNotificationClickedHandler OnNotificationClicked
	{
		add
		{
			OnNotificationClickedHandler onNotificationClickedHandler = this.m_OnNotificationClicked;
			OnNotificationClickedHandler onNotificationClickedHandler2;
			do
			{
				onNotificationClickedHandler2 = onNotificationClickedHandler;
				onNotificationClickedHandler = Interlocked.CompareExchange(ref this.m_OnNotificationClicked, (OnNotificationClickedHandler)Delegate.Combine(onNotificationClickedHandler2, value), onNotificationClickedHandler);
			}
			while (onNotificationClickedHandler != onNotificationClickedHandler2);
		}
		remove
		{
			OnNotificationClickedHandler onNotificationClickedHandler = this.m_OnNotificationClicked;
			OnNotificationClickedHandler onNotificationClickedHandler2;
			do
			{
				onNotificationClickedHandler2 = onNotificationClickedHandler;
				onNotificationClickedHandler = Interlocked.CompareExchange(ref this.m_OnNotificationClicked, (OnNotificationClickedHandler)Delegate.Remove(onNotificationClickedHandler2, value), onNotificationClickedHandler);
			}
			while (onNotificationClickedHandler != onNotificationClickedHandler2);
		}
	}

	public event OnNotificationsReceivedHandler OnNotificationsReceived
	{
		add
		{
			OnNotificationsReceivedHandler onNotificationsReceivedHandler = this.m_OnNotificationsReceived;
			OnNotificationsReceivedHandler onNotificationsReceivedHandler2;
			do
			{
				onNotificationsReceivedHandler2 = onNotificationsReceivedHandler;
				onNotificationsReceivedHandler = Interlocked.CompareExchange(ref this.m_OnNotificationsReceived, (OnNotificationsReceivedHandler)Delegate.Combine(onNotificationsReceivedHandler2, value), onNotificationsReceivedHandler);
			}
			while (onNotificationsReceivedHandler != onNotificationsReceivedHandler2);
		}
		remove
		{
			OnNotificationsReceivedHandler onNotificationsReceivedHandler = this.m_OnNotificationsReceived;
			OnNotificationsReceivedHandler onNotificationsReceivedHandler2;
			do
			{
				onNotificationsReceivedHandler2 = onNotificationsReceivedHandler;
				onNotificationsReceivedHandler = Interlocked.CompareExchange(ref this.m_OnNotificationsReceived, (OnNotificationsReceivedHandler)Delegate.Remove(onNotificationsReceivedHandler2, value), onNotificationsReceivedHandler);
			}
			while (onNotificationsReceivedHandler != onNotificationsReceivedHandler2);
		}
	}

	public abstract bool Initialize(bool willHandleReceivedNotifications, int startId = 0, bool incrementalId = false);

	public abstract void PostLocalNotification(string title, string text, int id, IDictionary<string, string> userData = null, string notificationProfile = null, int badgeNumber = -1, ICollection<Button> buttons = null);

	public abstract void ScheduleNotification(int triggerInSeconds, string title, string text, int id, IDictionary<string, string> userData = null, string notificationProfile = null, int badgeNumber = -1, ICollection<Button> buttons = null);

	public void ScheduleNotification(DateTime triggerDateTime, string title, string text, int id, IDictionary<string, string> userData = null, string notificationProfile = null, int badgeNumber = -1, ICollection<Button> buttons = null)
	{
		ScheduleNotification(TimeUtils.ToSecondsFromNow(triggerDateTime), title, text, id, userData, notificationProfile, badgeNumber, buttons);
	}

	public abstract void ScheduleNotificationRepeating(int firstTriggerInSeconds, int intervalSeconds, string title, string text, int id, IDictionary<string, string> userData = null, string notificationProfile = null, int badgeNumber = -1, ICollection<Button> buttons = null);

	public void ScheduleNotificationRepeating(DateTime firstTriggerDateTime, int intervalSeconds, string title, string text, int id, IDictionary<string, string> userData = null, string notificationProfile = null, int badgeNumber = -1, ICollection<Button> buttons = null)
	{
		ScheduleNotificationRepeating(TimeUtils.ToSecondsFromNow(firstTriggerDateTime), intervalSeconds, title, text, id, userData, notificationProfile, badgeNumber, buttons);
	}

	public abstract bool NotificationsEnabled();

	public abstract bool NotificationsAllowed();

	public abstract void SetNotificationsEnabled(bool enabled);

	public abstract bool PushNotificationsEnabled();

	public abstract bool SetPushNotificationsEnabled(bool enable);

	public abstract void CancelNotification(int id);

	public abstract void HideNotification(int id);

	public abstract void CancelAllNotifications();

	public abstract void HideAllNotifications();

	public abstract int GetBadge();

	public abstract void SetBadge(int bandgeNumber);

	protected bool OnSendRegistrationIdHasSubscribers()
	{
		return this.OnSendRegistrationId != null;
	}

	protected void _OnSendRegistrationId(string providerName, string registrationId)
	{
		this.OnSendRegistrationId(providerName, registrationId);
	}

	protected bool OnNotificationClickedHasSubscribers()
	{
		return this.OnNotificationClicked != null;
	}

	protected void _OnNotificationClicked(ReceivedNotification notification)
	{
		this.OnNotificationClicked(notification);
	}

	protected bool OnNotificationsReceivedHasSubscribers()
	{
		return this.OnNotificationsReceived != null;
	}

	protected void _OnNotificationsReceived(IList<ReceivedNotification> receivedNotifications)
	{
		this.OnNotificationsReceived(receivedNotifications);
	}

	protected virtual void OnDestroy()
	{
		m_instance = null;
	}

	protected void NotSupported(string feature = null)
	{
		if (feature == null)
		{
			Debug.LogWarning("UTNotifications: not supported on this platform");
		}
		else
		{
			Debug.LogWarning("UTNotifications: " + feature + " feature is not supported on this platform");
		}
	}

	protected bool CheckInitialized()
	{
		if (!m_initialized)
		{
			Debug.LogError("Please call UTNotifications.Manager.Instance.Initialize(...) first!");
		}
		return m_initialized;
	}

	private static void InstanceRequired()
	{
		if (!m_instance)
		{
			GameObject gameObject = new GameObject("UTNotificationsManager");
			m_instance = gameObject.AddComponent<ManagerImpl>();
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
		}
	}
}
