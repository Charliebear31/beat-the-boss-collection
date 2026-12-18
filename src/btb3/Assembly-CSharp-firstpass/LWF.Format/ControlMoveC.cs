using System.IO;

namespace LWF.Format;

public class ControlMoveC
{
	public int placeId;

	public int colorTransformId;

	public ControlMoveC()
	{
	}

	public ControlMoveC(BinaryReader br)
	{
		placeId = br.ReadInt32();
		colorTransformId = br.ReadInt32();
	}
}
