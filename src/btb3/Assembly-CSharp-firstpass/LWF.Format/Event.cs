using System.IO;

namespace LWF.Format;

public class Event : StringBase
{
	public Event()
	{
	}

	public Event(BinaryReader br)
	{
		stringId = br.ReadInt32();
	}
}
