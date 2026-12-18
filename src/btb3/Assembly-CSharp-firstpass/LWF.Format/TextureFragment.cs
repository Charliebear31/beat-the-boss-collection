using System.IO;
using System.Text.RegularExpressions;

namespace LWF.Format;

public class TextureFragment
{
	public int stringId;

	public int textureId;

	public int rotated;

	public int x;

	public int y;

	public int u;

	public int v;

	public int w;

	public int h;

	public string filename;

	public TextureFragment()
	{
	}

	public TextureFragment(BinaryReader br)
	{
		stringId = br.ReadInt32();
		textureId = br.ReadInt32();
		rotated = br.ReadInt32();
		x = br.ReadInt32();
		y = br.ReadInt32();
		u = br.ReadInt32();
		v = br.ReadInt32();
		w = br.ReadInt32();
		h = br.ReadInt32();
	}

	public void SetFilename(Data data)
	{
		filename = Regex.Replace(data.strings[stringId], "\\.[^\\.]*$", string.Empty);
	}
}
