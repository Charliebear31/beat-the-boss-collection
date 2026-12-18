using System.IO;

namespace LWF.Format;

public class Movie
{
	public int depths;

	public int labelOffset;

	public int labels;

	public int frameOffset;

	public int frames;

	public int clipEventId;

	public int clipEvents;

	public Movie()
	{
	}

	public Movie(BinaryReader br)
	{
		depths = br.ReadInt32();
		labelOffset = br.ReadInt32();
		labels = br.ReadInt32();
		frameOffset = br.ReadInt32();
		frames = br.ReadInt32();
		clipEventId = br.ReadInt32();
		clipEvents = br.ReadInt32();
	}
}
