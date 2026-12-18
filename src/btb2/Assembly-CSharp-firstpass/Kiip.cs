using System;
using System.Runtime.CompilerServices;
using UnityEngine;

public class Kiip : MonoBehaviour
{
	public class Content
	{
		public string momentId;

		public int quantity;

		public string transactionId;

		public string signature;

		public static Content fromCommaDelimitedString(string commaString)
		{
			Content content = new Content();
			string[] array = commaString.Split(new string[1] { "," }, StringSplitOptions.None);
			if (array.Length == 4)
			{
				content.momentId = array[0];
				content.quantity = int.Parse(array[1]);
				content.transactionId = array[2];
				content.signature = array[3];
			}
			return content;
		}

		public override string ToString()
		{
			return $"[Content] momentId: {momentId}, quantity: {quantity}, transactionId: {transactionId}, signature: {signature}";
		}
	}

	internal class KiipAndroid
	{
		private static AndroidJavaObject _plugin;

		static KiipAndroid()
		{
			if (Application.platform == RuntimePlatform.Android)
			{
				using (AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.kiip.KiipPlugin"))
				{
					_plugin = androidJavaClass.CallStatic<AndroidJavaObject>("instance", new object[0]);
				}
			}
		}

		public static void setShouldAutorotate(bool shouldAutorotate)
		{
		}

		public static void setInterfaceOrientation(DeviceOrientation orientation)
		{
		}

		public static void setEmail(string email)
		{
			if (Application.platform == RuntimePlatform.Android)
			{
				_plugin.Call("setEmail", email);
			}
		}

		public static void setGender(string gender)
		{
			if (Application.platform == RuntimePlatform.Android)
			{
				_plugin.Call("setGender", gender);
			}
		}

		public static void setBirthday(int birthday)
		{
			if (Application.platform == RuntimePlatform.Android)
			{
				_plugin.Call("setBirthday", birthday);
			}
		}

		public static void init(string appKey, string appSecret)
		{
			if (Application.platform == RuntimePlatform.Android)
			{
				_plugin.Call("init", appKey, appSecret);
			}
		}

		public static void startSession()
		{
			if (Application.platform == RuntimePlatform.Android)
			{
				_plugin.Call("startSession");
			}
		}

		public static void endSession()
		{
			if (Application.platform == RuntimePlatform.Android)
			{
				_plugin.Call("endSession");
			}
		}

		public static void saveMoment(string momentId, double val)
		{
			if (Application.platform == RuntimePlatform.Android)
			{
				_plugin.Call("saveMoment", momentId, val);
			}
		}
	}

	public string iOSappKey;

	public string iOSappSecret;

	public string androidAppKey;

	public string androidAppSecret;

	private static Kiip _instance;

	public static Kiip instance => _instance;

	public bool shouldAutoRotate
	{
		set
		{
			if (_instance != null)
			{
				KiipAndroid.setShouldAutorotate(value);
			}
		}
	}

	public DeviceOrientation interfaceOrientation
	{
		set
		{
			if (_instance != null)
			{
				KiipAndroid.setInterfaceOrientation(value);
			}
		}
	}

	public string email
	{
		set
		{
			if (_instance != null)
			{
				KiipAndroid.setEmail(value);
			}
		}
	}

	public string gender
	{
		set
		{
			if (_instance != null)
			{
				KiipAndroid.setGender(value);
			}
		}
	}

	public DateTime birthday
	{
		set
		{
			int num = (int)(value - new DateTime(1970, 1, 1)).TotalSeconds;
			if (_instance != null)
			{
				KiipAndroid.setBirthday(num);
			}
		}
	}

	[method: MethodImpl(32)]
	public static event Action<string> sessionFailedToStartEvent;

	[method: MethodImpl(32)]
	public static event Action sessionStartedEvent;

	[method: MethodImpl(32)]
	public static event Action<string> onSaveMomentFailedEvent;

	[method: MethodImpl(32)]
	public static event Action onSaveMomentFinishedEvent;

	[method: MethodImpl(32)]
	public static event Action<Content> onContentEvent;

	[method: MethodImpl(32)]
	public static event Action onShowNotificationEvent;

	[method: MethodImpl(32)]
	public static event Action onClickNotificationEvent;

	[method: MethodImpl(32)]
	public static event Action onDismissNotificationEvent;

	[method: MethodImpl(32)]
	public static event Action onShowModalEvent;

	[method: MethodImpl(32)]
	public static event Action onDismissModalEvent;

	[method: MethodImpl(32)]
	public static event Action onShowPoptartEvent;

	[method: MethodImpl(32)]
	public static event Action onDismissPoptartEvent;

	[method: MethodImpl(32)]
	public static event Action onVideoShowEvent;

	[method: MethodImpl(32)]
	public static event Action onVideoDismissEvent;

	public void sessionFailedToStart(string param)
	{
		if (Kiip.sessionFailedToStartEvent != null)
		{
			if (string.IsNullOrEmpty(param))
			{
				param = "Kiip Error";
			}
			Kiip.sessionFailedToStartEvent(param);
		}
	}

	public void sessionStarted(string empty)
	{
		if (Kiip.sessionStartedEvent != null)
		{
			Kiip.sessionStartedEvent();
		}
	}

	public void onSaveMomentFailed(string param)
	{
		if (Kiip.onSaveMomentFailedEvent != null)
		{
			if (string.IsNullOrEmpty(param))
			{
				param = "Kiip Error";
			}
			Kiip.onSaveMomentFailedEvent(param);
		}
	}

	public void onSaveMomentFinished(string empty)
	{
		if (Kiip.onSaveMomentFinishedEvent != null)
		{
			Kiip.onSaveMomentFinishedEvent();
		}
	}

	public void onContent(string commaDelimitedString)
	{
		if (Kiip.onContentEvent != null)
		{
			Kiip.onContentEvent(Content.fromCommaDelimitedString(commaDelimitedString));
		}
	}

	public void onShowNotification(string empty)
	{
		if (Kiip.onShowNotificationEvent != null)
		{
			Kiip.onShowNotificationEvent();
		}
	}

	public void onClickNotification(string empty)
	{
		if (Kiip.onClickNotificationEvent != null)
		{
			Kiip.onClickNotificationEvent();
		}
	}

	public void onDismissNotification(string empty)
	{
		if (Kiip.onDismissNotificationEvent != null)
		{
			Kiip.onDismissNotificationEvent();
		}
	}

	public void onShowModal(string empty)
	{
		if (Kiip.onShowModalEvent != null)
		{
			Kiip.onShowModalEvent();
		}
	}

	public void onDismissModal(string empty)
	{
		if (Kiip.onDismissModalEvent != null)
		{
			Kiip.onDismissModalEvent();
		}
	}

	public void onShowPoptart(string empty)
	{
		if (Kiip.onShowPoptartEvent != null)
		{
			Kiip.onShowPoptartEvent();
		}
	}

	public void onDismissPoptart(string empty)
	{
		if (Kiip.onDismissPoptartEvent != null)
		{
			Kiip.onDismissPoptartEvent();
		}
	}

	public void onVideoShow(string empty)
	{
		if (Kiip.onVideoShowEvent != null)
		{
			Kiip.onVideoShowEvent();
		}
	}

	public void onVideoDismiss(string empty)
	{
		if (Kiip.onVideoDismissEvent != null)
		{
			Kiip.onVideoDismissEvent();
		}
	}

	private void Awake()
	{
		string empty = string.Empty;
		string empty2 = string.Empty;
		empty = androidAppKey;
		empty2 = androidAppSecret;
		if (empty.Length == 0 || empty2.Length == 0)
		{
			Debug.LogError("Enter your appKey and appSecret in the Kiip inspector for any platforms you support!");
			UnityEngine.Object.Destroy(base.gameObject);
			return;
		}
		UnityEngine.Object[] array = UnityEngine.Object.FindObjectsOfType(typeof(Kiip));
		if (array.Length > 1)
		{
			UnityEngine.Object.Destroy(base.gameObject);
			return;
		}
		_instance = this;
		UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
		base.name = "Kiip";
		KiipAndroid.init(empty, empty2);
	}

	private void OnApplicationPause(bool didPause)
	{
		if (didPause)
		{
			if (_instance != null)
			{
				KiipAndroid.endSession();
			}
		}
		else if (_instance != null)
		{
			KiipAndroid.startSession();
		}
	}

	public static void saveMoment(string momentId)
	{
		if (_instance != null)
		{
			saveMoment(momentId, double.MinValue);
		}
	}

	public static void saveMoment(string momentId, double val)
	{
		if (_instance != null)
		{
			KiipAndroid.saveMoment(momentId, val);
		}
	}
}
