public class MessageAddHeart : Message
{
	public int Amount { get; private set; }

	public MessageAddHeart(int amount)
	{
		Amount = amount;
		register("MSG_ADD_HEART");
	}
}
