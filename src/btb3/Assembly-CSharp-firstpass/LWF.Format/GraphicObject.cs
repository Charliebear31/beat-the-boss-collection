using System.IO;

namespace LWF.Format;

public class GraphicObject
{
	public enum Type
	{
		BITMAP,
		BITMAPEX,
		TEXT,
		GRAPHIC_OBJECT_MAX
	}

	public int graphicObjectType;

	public int graphicObjectId;

	public GraphicObject()
	{
	}

	public GraphicObject(BinaryReader br)
	{
		graphicObjectType = br.ReadInt32();
		graphicObjectId = br.ReadInt32();
	}
}
