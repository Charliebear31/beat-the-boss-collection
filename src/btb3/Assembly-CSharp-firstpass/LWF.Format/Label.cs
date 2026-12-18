using System.IO;

namespace LWF.Format;

public class Label : StringBase
{
	public int frameNo;

	public Label()
	{
	}

	public Label(BinaryReader br)
	{
		stringId = br.ReadInt32();
		frameNo = br.ReadInt32();
	}
}
