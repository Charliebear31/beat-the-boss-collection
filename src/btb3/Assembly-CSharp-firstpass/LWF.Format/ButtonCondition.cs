using System.IO;

namespace LWF.Format;

public class ButtonCondition
{
	public enum Condition
	{
		ROLLOVER = 1,
		ROLLOUT = 2,
		PRESS = 4,
		RELEASE = 8,
		DRAGOUT = 0x10,
		DRAGOVER = 0x20,
		RELEASEOUTSIDE = 0x40,
		KEYPRESS = 0x80
	}

	public int condition;

	public int keyCode;

	public int animationId;

	public ButtonCondition()
	{
	}

	public ButtonCondition(BinaryReader br)
	{
		condition = br.ReadInt32();
		keyCode = br.ReadInt32();
		animationId = br.ReadInt32();
	}
}
