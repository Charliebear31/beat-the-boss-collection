public class MessageAddCoins : Message
{
	public float TotalAmount { get; private set; }

	public float AmountOnGround { get; private set; }

	public MessageAddCoins(float iTotalAmount)
	{
		new MessageAddCoins(iTotalAmount, 0f);
	}

	public MessageAddCoins(float iTotalAmount, float iAmountOnGround)
	{
		TotalAmount = iTotalAmount;
		AmountOnGround = iAmountOnGround;
		register("MSG_ADD_COIN");
	}
}
