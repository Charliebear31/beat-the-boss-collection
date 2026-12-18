using System.IO;

namespace LWF;

public class Translate
{
	public float translateX;

	public float translateY;

	public Translate(BinaryReader br)
	{
		translateX = br.ReadSingle();
		translateY = br.ReadSingle();
	}

	public Translate()
	{
		translateX = 0f;
		translateY = 0f;
	}
}
