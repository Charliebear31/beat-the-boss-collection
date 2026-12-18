public class MessageAddCash : Message
{
	public float Amount { get; private set; }

	public MessageAddCash(float amount)
	{
		Amount = amount;
		register("MSG_ADD_CASH");
	}
}
