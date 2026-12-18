using System.IO;

namespace LWF;

public class AlphaTransform
{
	public float alpha;

	public AlphaTransform(BinaryReader br)
	{
		alpha = br.ReadSingle();
	}

	public AlphaTransform()
	{
		alpha = 1f;
	}

	public AlphaTransform(float a)
	{
		alpha = a;
	}
}
