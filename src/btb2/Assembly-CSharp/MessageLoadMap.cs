using UnityEngine;

public class MessageLoadMap : Message
{
	public GameObject sender { get; private set; }

	public MessageLoadMap(GameObject iSender)
	{
		sender = iSender;
		register("MSG_LOAD_MAP");
	}
}
