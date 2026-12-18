using System.IO;

namespace LWF.Format;

public class Graphic
{
	public int graphicObjectId;

	public int graphicObjects;

	public Graphic()
	{
	}

	public Graphic(BinaryReader br)
	{
		graphicObjectId = br.ReadInt32();
		graphicObjects = br.ReadInt32();
	}
}
