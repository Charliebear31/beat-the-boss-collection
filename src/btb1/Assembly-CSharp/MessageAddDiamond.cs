public class MessageAddDiamond : Message
{
	public float Amount { get; private set; }

	public MessageAddDiamond(float amount)
	{
		Amount = amount;
		register("MSG_ADD_DIAMOND");
	}

	public MessageAddDiamond(float amount, int dropCount)
	{
		if (amount < (float)dropCount)
		{
			Amount = amount;
		}
		else
		{
			new MessageCreateDiamonds(dropCount);
			Amount = amount - (float)dropCount;
		}
		register("MSG_ADD_DIAMOND");
	}
}
