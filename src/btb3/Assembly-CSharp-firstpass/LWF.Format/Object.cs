using System.IO;

namespace LWF.Format;

public class Object
{
	public enum Type
	{
		BUTTON,
		GRAPHIC,
		MOVIE,
		BITMAP,
		BITMAPEX,
		TEXT,
		PARTICLE,
		PROGRAMOBJECT,
		ATTACHEDMOVIE,
		OBJECT_MAX
	}

	public int objectType;

	public int objectId;

	public Object()
	{
	}

	public Object(BinaryReader br)
	{
		objectType = br.ReadInt32();
		objectId = br.ReadInt32();
	}
}
