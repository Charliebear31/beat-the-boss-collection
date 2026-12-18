public class MessageChangeBossHair : Message
{
	public int hairType;

	public int sequenceVariable;

	public MessageChangeBossHair(int iHairType, int iSequenceValue)
	{
		hairType = iHairType;
		sequenceVariable = iSequenceValue;
		register("MSG_CHANGE_BOSS_HAIR");
	}
}
