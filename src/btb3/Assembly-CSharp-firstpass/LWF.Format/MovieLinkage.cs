using System.IO;

namespace LWF.Format;

public class MovieLinkage : StringBase
{
	public int movieId;

	public MovieLinkage()
	{
	}

	public MovieLinkage(BinaryReader br)
	{
		stringId = br.ReadInt32();
		movieId = br.ReadInt32();
	}
}
