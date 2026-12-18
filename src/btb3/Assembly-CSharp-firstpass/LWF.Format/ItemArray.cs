using System.IO;

namespace LWF.Format;

public class ItemArray
{
	public int offset;

	public int length;

	public ItemArray()
	{
	}

	public ItemArray(BinaryReader br)
	{
		offset = br.ReadInt32();
		length = br.ReadInt32();
	}
}
