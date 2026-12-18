using System.IO;

namespace LWF;

public class Color
{
	public float red;

	public float green;

	public float blue;

	public float alpha;

	public Color(BinaryReader br)
	{
		red = br.ReadSingle();
		green = br.ReadSingle();
		blue = br.ReadSingle();
		alpha = br.ReadSingle();
	}

	public Color()
	{
	}

	public Color(float r, float g, float b, float a)
	{
		Set(r, g, b, a);
	}

	public void Set(float r, float g, float b, float a)
	{
		red = r;
		green = g;
		blue = b;
		alpha = a;
	}

	public void Set(Color c)
	{
		red = c.red;
		green = c.green;
		blue = c.blue;
		alpha = c.alpha;
	}

	public bool Equals(Color c)
	{
		return red == c.red && green == c.green && blue == c.blue && alpha == c.alpha;
	}
}
