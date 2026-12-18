namespace LWF.Format;

public class TextureReplacement : Texture
{
	public TextureReplacement(string fname, Constant fmt, int w, int h, float s)
	{
		filename = fname;
		format = (int)fmt;
		width = w;
		height = h;
		scale = s;
	}
}
