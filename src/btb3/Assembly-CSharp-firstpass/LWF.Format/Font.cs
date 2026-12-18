using System.IO;

namespace LWF.Format;

public class Font
{
	public int stringId;

	public float letterspacing;

	public Font()
	{
	}

	public Font(BinaryReader br)
	{
		stringId = br.ReadInt32();
		letterspacing = br.ReadSingle();
	}
}
