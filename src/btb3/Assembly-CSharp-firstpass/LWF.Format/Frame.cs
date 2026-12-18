using System.IO;

namespace LWF.Format;

public class Frame
{
	public int controlOffset;

	public int controls;

	public Frame()
	{
	}

	public Frame(BinaryReader br)
	{
		controlOffset = br.ReadInt32();
		controls = br.ReadInt32();
	}
}
