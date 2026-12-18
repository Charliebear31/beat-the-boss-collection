public class MessageMakeSound : Message
{
	private int month = 7;

	public int Month
	{
		get
		{
			return month;
		}
		set
		{
			if (value > 0 && value < 13)
			{
				month = value;
			}
		}
	}

	public MessageMakeSound()
	{
		register("HUD");
	}
}
