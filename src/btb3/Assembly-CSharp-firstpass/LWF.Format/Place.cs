using System.IO;

namespace LWF.Format;

public class Place
{
	public int depth;

	public int objectId;

	public int instanceId;

	public int matrixId;

	public Place()
	{
	}

	public Place(BinaryReader br)
	{
		depth = br.ReadInt32();
		objectId = br.ReadInt32();
		instanceId = br.ReadInt32();
		matrixId = br.ReadInt32();
	}
}
