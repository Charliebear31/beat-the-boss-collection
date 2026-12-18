using System.IO;

namespace LWF.Format;

public class MovieClipEvent
{
	public enum ClipEvent
	{
		LOAD = 1,
		UNLOAD = 2,
		ENTERFRAME = 4
	}

	public int clipEvent;

	public int animationId;

	public MovieClipEvent()
	{
	}

	public MovieClipEvent(BinaryReader br)
	{
		clipEvent = br.ReadInt32();
		animationId = br.ReadInt32();
	}
}
