using System.IO;

namespace LWF.Format;

public class String
{
	public int stringOffset;

	public int stringLength;

	public String()
	{
	}

	public String(BinaryReader br)
	{
		stringOffset = br.ReadInt32();
		stringLength = br.ReadInt32();
	}
}
