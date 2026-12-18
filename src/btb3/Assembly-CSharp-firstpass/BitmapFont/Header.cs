using System.IO;

namespace BitmapFont;

public class Header
{
	public short fontSize;

	public short fontAscent;

	public short metricCount;

	public short sheetWidth;

	public short sheetHeight;

	public Header(BinaryReader br)
	{
		fontSize = br.ReadInt16();
		fontAscent = br.ReadInt16();
		metricCount = br.ReadInt16();
		sheetWidth = br.ReadInt16();
		sheetHeight = br.ReadInt16();
	}
}
