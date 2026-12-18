using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BitmapFont;

public class Data
{
	public Header header;

	public short[] indecies;

	public Metric[] metrics;

	public string textureName;

	public Data(byte[] bytes)
	{
		Stream input = new MemoryStream(bytes);
		BinaryReader binaryReader = new BinaryReader(input);
		header = new Header(binaryReader);
		indecies = new short[256];
		for (int i = 0; i < 256; i++)
		{
			indecies[i] = binaryReader.ReadInt16();
		}
		metrics = new Metric[header.metricCount];
		for (int j = 0; j < header.metricCount; j++)
		{
			metrics[j] = new Metric(binaryReader);
		}
		List<byte> list = new List<byte>();
		while (true)
		{
			byte b = binaryReader.ReadByte();
			if (b == 0)
			{
				break;
			}
			list.Add(b);
		}
		textureName = Encoding.UTF8.GetString(list.ToArray());
	}
}
