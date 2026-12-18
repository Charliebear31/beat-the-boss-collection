using System.IO;

namespace LWF.Format;

public class ControlMoveM
{
	public int placeId;

	public int matrixId;

	public ControlMoveM()
	{
	}

	public ControlMoveM(BinaryReader br)
	{
		placeId = br.ReadInt32();
		matrixId = br.ReadInt32();
	}
}
