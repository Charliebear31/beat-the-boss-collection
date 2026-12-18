using System.IO;

namespace LWF.Format;

public class ControlMoveMC
{
	public int placeId;

	public int matrixId;

	public int colorTransformId;

	public ControlMoveMC()
	{
	}

	public ControlMoveMC(BinaryReader br)
	{
		placeId = br.ReadInt32();
		matrixId = br.ReadInt32();
		colorTransformId = br.ReadInt32();
	}
}
