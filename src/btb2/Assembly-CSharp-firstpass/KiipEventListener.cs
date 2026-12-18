using UnityEngine;

public class KiipEventListener : MonoBehaviour
{
	private void OnEnable()
	{
		Kiip.sessionFailedToStartEvent += sessionFailedToStartEvent;
		Kiip.sessionStartedEvent += sessionStartedEvent;
		Kiip.onSaveMomentFailedEvent += onSaveMomentFailedEvent;
		Kiip.onSaveMomentFinishedEvent += onSaveMomentFinishedEvent;
		Kiip.onContentEvent += onContentEvent;
		Kiip.onShowNotificationEvent += onShowNotificationEvent;
		Kiip.onClickNotificationEvent += onClickNotificationEvent;
		Kiip.onDismissNotificationEvent += onDismissNotificationEvent;
		Kiip.onShowModalEvent += onShowModalEvent;
		Kiip.onDismissModalEvent += onDismissModalEvent;
		Kiip.onShowPoptartEvent += onShowPoptartEvent;
		Kiip.onDismissPoptartEvent += onDismissPoptartEvent;
		Kiip.onVideoShowEvent += onVideoShowEvent;
		Kiip.onVideoDismissEvent += onVideoDismissEvent;
	}

	private void OnDisable()
	{
		Kiip.sessionFailedToStartEvent -= sessionFailedToStartEvent;
		Kiip.sessionStartedEvent -= sessionStartedEvent;
		Kiip.onSaveMomentFailedEvent -= onSaveMomentFailedEvent;
		Kiip.onSaveMomentFinishedEvent -= onSaveMomentFinishedEvent;
		Kiip.onContentEvent -= onContentEvent;
		Kiip.onShowNotificationEvent -= onShowNotificationEvent;
		Kiip.onClickNotificationEvent -= onClickNotificationEvent;
		Kiip.onDismissNotificationEvent -= onDismissNotificationEvent;
		Kiip.onShowModalEvent -= onShowModalEvent;
		Kiip.onDismissModalEvent -= onDismissModalEvent;
		Kiip.onShowPoptartEvent -= onShowPoptartEvent;
		Kiip.onDismissPoptartEvent -= onDismissPoptartEvent;
		Kiip.onVideoShowEvent -= onVideoShowEvent;
		Kiip.onVideoDismissEvent -= onVideoDismissEvent;
	}

	private void sessionFailedToStartEvent(string param)
	{
		Debug.Log("sessionFailedToStartEvent: " + param);
	}

	private void sessionStartedEvent()
	{
		Debug.Log("sessionStartedEvent");
	}

	private void onSaveMomentFailedEvent(string param)
	{
		Debug.Log("onSaveMomentFailedEvent: " + param);
	}

	private void onSaveMomentFinishedEvent()
	{
		Debug.Log("onSaveMomentFinishedEvent");
	}

	private void onContentEvent(Kiip.Content content)
	{
		Debug.Log("onContentEvent: " + content);
	}

	private void onShowNotificationEvent()
	{
		Debug.Log("onShowNotificationEvent");
	}

	private void onClickNotificationEvent()
	{
		Debug.Log("onClickNotificationEvent");
	}

	private void onDismissNotificationEvent()
	{
		Debug.Log("onDismissNotificationEvent");
	}

	private void onShowModalEvent()
	{
		Debug.Log("onShowModalEvent");
	}

	private void onDismissModalEvent()
	{
		Debug.Log("onDismissModalEvent");
	}

	private void onShowPoptartEvent()
	{
		Debug.Log("onShowPoptartEvent");
	}

	private void onDismissPoptartEvent()
	{
		Debug.Log("onDismissPoptartEvent");
	}

	private void onVideoShowEvent()
	{
		Debug.Log("onVideoShowEvent");
	}

	private void onVideoDismissEvent()
	{
		Debug.Log("onVideoDismissEvent");
	}
}
