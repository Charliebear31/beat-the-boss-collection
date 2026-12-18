namespace LWF.Format;

public class TextureFragmentReplacement : TextureFragment
{
	private TextureFragmentReplacement(string fname, int texId, int rot, int tx, int ty, int tu, int tv, int tw, int th)
	{
		filename = fname;
		textureId = texId;
		rotated = rot;
		x = tx;
		y = ty;
		u = tu;
		v = tv;
		w = tw;
		h = th;
	}
}
