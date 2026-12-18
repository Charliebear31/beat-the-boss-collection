using System.IO;

namespace BitmapFont;

public class Metric
{
	public float advance;

	public short u;

	public short v;

	public sbyte bearingX;

	public sbyte bearingY;

	public byte width;

	public byte height;

	public byte first;

	public byte second;

	public byte prevNum;

	public byte nextNum;

	public Metric()
	{
	}

	public Metric(BinaryReader br)
	{
		advance = br.ReadSingle();
		u = br.ReadInt16();
		v = br.ReadInt16();
		bearingX = br.ReadSByte();
		bearingY = br.ReadSByte();
		width = br.ReadByte();
		height = br.ReadByte();
		first = br.ReadByte();
		second = br.ReadByte();
		prevNum = br.ReadByte();
		nextNum = br.ReadByte();
	}
}
