using System.Collections;
using UnityEngine;

[AddComponentMenu("Library/Messenger")]
public class MessageController : MonoBehaviour
{
	private Hashtable listeners = new Hashtable();

	public static MessageController instance;

	private void Awake()
	{
		if (instance == null)
		{
			instance = this;
		}
		else
		{
			Object.Destroy(base.gameObject);
		}
		Object.DontDestroyOnLoad(this);
	}

	public void Listen(string listenerType, GameObject go)
	{
		if (listeners[listenerType] == null)
		{
			listeners[listenerType] = new ArrayList();
		}
		ArrayList arrayList = (ArrayList)listeners[listenerType];
		if (!arrayList.Contains(go))
		{
			arrayList.Add(go);
		}
	}

	public void Listen(string listenerType, Component component)
	{
		Listen(listenerType, component.gameObject);
	}

	public void StopListen(string listenerType, GameObject go)
	{
		((ArrayList)listeners[listenerType])?.Remove(go);
	}

	public void Send(Message msg)
	{
		ArrayList arrayList = (ArrayList)listeners[msg.listenerType];
		if (arrayList == null)
		{
			return;
		}
		for (int i = 0; i < arrayList.Count; i++)
		{
			GameObject gameObject = (GameObject)arrayList[i];
			if (gameObject != null)
			{
				gameObject.SendMessage(msg.methodName, msg, SendMessageOptions.DontRequireReceiver);
				continue;
			}
			arrayList.RemoveAt(i);
			i--;
		}
	}
}
