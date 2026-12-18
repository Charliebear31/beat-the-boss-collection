using System.IO;

namespace LWF.Format;

public class Button
{
	public int width;

	public int height;

	public int matrixId;

	public int colorTransformId;

	public int conditionId;

	public int conditions;

	public Button()
	{
	}

	public Button(BinaryReader br)
	{
		width = br.ReadInt32();
		height = br.ReadInt32();
		matrixId = br.ReadInt32();
		colorTransformId = br.ReadInt32();
		conditionId = br.ReadInt32();
		conditions = br.ReadInt32();
	}
}
