using System.IO;

namespace LWF.Format;

public class Text
{
	public int matrixId;

	public int nameStringId;

	public int textPropertyId;

	public int stringId;

	public int colorId;

	public int width;

	public int height;

	public Text()
	{
	}

	public Text(BinaryReader br)
	{
		matrixId = br.ReadInt32();
		nameStringId = br.ReadInt32();
		textPropertyId = br.ReadInt32();
		stringId = br.ReadInt32();
		colorId = br.ReadInt32();
		width = br.ReadInt32();
		height = br.ReadInt32();
	}
}
