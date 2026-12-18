using System.IO;

namespace LWF.Format;

public class Control
{
	public enum Type
	{
		MOVE,
		MOVEM,
		MOVEC,
		MOVEMC,
		ANIMATION,
		CONTROL_MAX
	}

	public int controlType;

	public int controlId;

	public Control()
	{
	}

	public Control(BinaryReader br)
	{
		controlType = br.ReadInt32();
		controlId = br.ReadInt32();
	}
}
