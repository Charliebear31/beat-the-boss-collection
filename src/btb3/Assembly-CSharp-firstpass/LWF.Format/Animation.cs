using System.IO;

namespace LWF.Format;

public class Animation
{
	public int animationOffset;

	public int animationLength;

	public Animation()
	{
	}

	public Animation(BinaryReader br)
	{
		animationOffset = br.ReadInt32();
		animationLength = br.ReadInt32();
	}
}
