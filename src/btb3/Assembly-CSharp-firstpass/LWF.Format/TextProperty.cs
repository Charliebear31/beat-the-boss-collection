using System.IO;

namespace LWF.Format;

public class TextProperty
{
	public enum Align
	{
		LEFT = 0,
		RIGHT = 1,
		CENTER = 2,
		ALIGN_MASK = 3,
		VERTICAL_BOTTOM = 4,
		VERTICAL_MIDDLE = 8,
		VERTICAL_MASK = 12
	}

	public int maxLength;

	public int fontId;

	public int fontHeight;

	public int align;

	public int leftMargin;

	public int rightMargin;

	public float letterSpacing;

	public int leading;

	public int strokeColorId;

	public int strokeWidth;

	public int shadowColorId;

	public int shadowOffsetX;

	public int shadowOffsetY;

	public int shadowBlur;

	public TextProperty()
	{
	}

	public TextProperty(BinaryReader br)
	{
		maxLength = br.ReadInt32();
		fontId = br.ReadInt32();
		fontHeight = br.ReadInt32();
		align = br.ReadInt32();
		leftMargin = br.ReadInt32();
		rightMargin = br.ReadInt32();
		letterSpacing = br.ReadSingle();
		leading = br.ReadInt32();
		strokeColorId = br.ReadInt32();
		strokeWidth = br.ReadInt32();
		shadowColorId = br.ReadInt32();
		shadowOffsetX = br.ReadInt32();
		shadowOffsetY = br.ReadInt32();
		shadowBlur = br.ReadInt32();
	}
}
