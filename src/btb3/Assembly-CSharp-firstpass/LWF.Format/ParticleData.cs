using System.IO;

namespace LWF.Format;

public class ParticleData
{
	public int stringId;

	public ParticleData()
	{
	}

	public ParticleData(BinaryReader br)
	{
		stringId = br.ReadInt32();
	}
}
