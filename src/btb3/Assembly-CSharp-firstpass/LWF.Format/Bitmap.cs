using System.IO;

namespace LWF.Format;

public class Bitmap
{
	public int matrixId;

	public int textureFragmentId;

	public Bitmap()
	{
	}

	public Bitmap(BinaryReader br)
	{
		matrixId = br.ReadInt32();
		textureFragmentId = br.ReadInt32();
	}
}
