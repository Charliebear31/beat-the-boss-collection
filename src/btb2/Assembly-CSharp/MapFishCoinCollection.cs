using UnityEngine;

public class MapFishCoinCollection : MonoBehaviour
{
	public tk2dButton button;

	public void Start()
	{
		button.ButtonPressedEvent += SayHello;
	}

	public void SayHello(tk2dButton iSenderButton)
	{
		MonoBehaviour.print("Hello");
	}
}
