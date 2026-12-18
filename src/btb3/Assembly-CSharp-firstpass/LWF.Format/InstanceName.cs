using System.IO;

namespace LWF.Format;

public class InstanceName : StringBase
{
	public InstanceName()
	{
	}

	public InstanceName(BinaryReader br)
	{
		stringId = br.ReadInt32();
	}
}
