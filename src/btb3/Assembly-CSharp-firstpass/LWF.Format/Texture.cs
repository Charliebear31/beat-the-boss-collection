using System.IO;
using System.Text.RegularExpressions;

namespace LWF.Format;

public class Texture
{
	public int stringId;

	public int format;

	public int width;

	public int height;

	public float scale;

	public string filename;

	public Texture()
	{
	}

	public Texture(BinaryReader br)
	{
		stringId = br.ReadInt32();
		format = br.ReadInt32();
		width = br.ReadInt32();
		height = br.ReadInt32();
		scale = br.ReadSingle();
	}

	public void SetFilename(Data data)
	{
		filename = Regex.Replace(data.strings[stringId], "\\.[^\\.]*$", string.Empty);
	}
}
