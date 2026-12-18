using System.IO;

namespace LWF.Format;

public class Particle
{
	public int matrixId;

	public int colorTransformId;

	public int particleDataId;

	public Particle()
	{
	}

	public Particle(BinaryReader br)
	{
		matrixId = br.ReadInt32();
		colorTransformId = br.ReadInt32();
		particleDataId = br.ReadInt32();
	}
}
