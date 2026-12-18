using System.IO;

namespace LWF.Format;

public class BitmapEx
{
	public enum Attribute
	{
		REPEAT_S = 1,
		REPEAT_T
	}

	public int matrixId;

	public int textureFragmentId;

	public int attribute;

	public float u;

	public float v;

	public float w;

	public float h;

	public BitmapEx()
	{
	}

	public BitmapEx(BinaryReader br)
	{
		matrixId = br.ReadInt32();
		textureFragmentId = br.ReadInt32();
		attribute = br.ReadInt32();
		u = br.ReadSingle();
		v = br.ReadSingle();
		w = br.ReadSingle();
		h = br.ReadSingle();
	}
}
