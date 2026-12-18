using System.IO;

namespace LWF.Format;

public class ProgramObject : StringBase
{
	public int width;

	public int height;

	public int matrixId;

	public int colorTransformId;

	public ProgramObject()
	{
	}

	public ProgramObject(BinaryReader br)
	{
		stringId = br.ReadInt32();
		width = br.ReadInt32();
		height = br.ReadInt32();
		matrixId = br.ReadInt32();
		colorTransformId = br.ReadInt32();
	}
}
