using System.IO;

namespace LWF;

public class ColorTransform
{
	public Color multi;

	public ColorTransform(BinaryReader br)
	{
		multi = new Color(br);
		new Color(br);
	}

	public ColorTransform(float multiRed = 1f, float multiGreen = 1f, float multiBlue = 1f, float multiAlpha = 1f)
	{
		multi = new Color(multiRed, multiGreen, multiBlue, multiAlpha);
	}

	public ColorTransform(ColorTransform c)
	{
		multi = new Color();
		Set(c);
	}

	public void Clear()
	{
		multi.Set(1f, 1f, 1f, 1f);
	}

	public ColorTransform Set(ColorTransform c)
	{
		multi.Set(c.multi);
		return this;
	}

	public bool SetWithComparing(ColorTransform c)
	{
		if (c == null)
		{
			return false;
		}
		Color color = c.multi;
		float red = color.red;
		float green = color.green;
		float blue = color.blue;
		float alpha = color.alpha;
		bool result = false;
		Color color2 = multi;
		if (color2.red != red)
		{
			color2.red = red;
			result = true;
		}
		if (color2.green != green)
		{
			color2.green = green;
			result = true;
		}
		if (color2.blue != blue)
		{
			color2.blue = blue;
			result = true;
		}
		if (color2.alpha != alpha)
		{
			color2.alpha = alpha;
			result = true;
		}
		return result;
	}
}
