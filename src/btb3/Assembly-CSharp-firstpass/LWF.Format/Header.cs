using System.IO;

namespace LWF.Format;

public class Header
{
	public byte id0;

	public byte id1;

	public byte id2;

	public byte id3;

	public byte formatVersion0;

	public byte formatVersion1;

	public byte formatVersion2;

	public byte option;

	public int width;

	public int height;

	public int frameRate;

	public int rootMovieId;

	public int nameStringId;

	public int backgroundColor;

	public ItemArray stringBytes;

	public ItemArray animationBytes;

	public ItemArray translate;

	public ItemArray matrix;

	public ItemArray color;

	public ItemArray alphaTransform;

	public ItemArray colorTransform;

	public ItemArray objectData;

	public ItemArray texture;

	public ItemArray textureFragment;

	public ItemArray bitmap;

	public ItemArray bitmapEx;

	public ItemArray font;

	public ItemArray textProperty;

	public ItemArray text;

	public ItemArray particleData;

	public ItemArray particle;

	public ItemArray programObject;

	public ItemArray graphicObject;

	public ItemArray graphic;

	public ItemArray animation;

	public ItemArray buttonCondition;

	public ItemArray button;

	public ItemArray label;

	public ItemArray instanceName;

	public ItemArray eventData;

	public ItemArray place;

	public ItemArray controlMoveM;

	public ItemArray controlMoveC;

	public ItemArray controlMoveMC;

	public ItemArray control;

	public ItemArray frame;

	public ItemArray movieClipEvent;

	public ItemArray movie;

	public ItemArray movieLinkage;

	public ItemArray stringData;

	public int lwfLength;

	public Header()
	{
	}

	public Header(BinaryReader br)
	{
		id0 = br.ReadByte();
		id1 = br.ReadByte();
		id2 = br.ReadByte();
		id3 = br.ReadByte();
		formatVersion0 = br.ReadByte();
		formatVersion1 = br.ReadByte();
		formatVersion2 = br.ReadByte();
		option = br.ReadByte();
		width = br.ReadInt32();
		height = br.ReadInt32();
		frameRate = br.ReadInt32();
		rootMovieId = br.ReadInt32();
		nameStringId = br.ReadInt32();
		backgroundColor = br.ReadInt32();
		stringBytes = new ItemArray(br);
		animationBytes = new ItemArray(br);
		translate = new ItemArray(br);
		matrix = new ItemArray(br);
		color = new ItemArray(br);
		alphaTransform = new ItemArray(br);
		colorTransform = new ItemArray(br);
		objectData = new ItemArray(br);
		texture = new ItemArray(br);
		textureFragment = new ItemArray(br);
		bitmap = new ItemArray(br);
		bitmapEx = new ItemArray(br);
		font = new ItemArray(br);
		textProperty = new ItemArray(br);
		text = new ItemArray(br);
		particleData = new ItemArray(br);
		particle = new ItemArray(br);
		programObject = new ItemArray(br);
		graphicObject = new ItemArray(br);
		graphic = new ItemArray(br);
		animation = new ItemArray(br);
		buttonCondition = new ItemArray(br);
		button = new ItemArray(br);
		label = new ItemArray(br);
		instanceName = new ItemArray(br);
		eventData = new ItemArray(br);
		place = new ItemArray(br);
		controlMoveM = new ItemArray(br);
		controlMoveC = new ItemArray(br);
		controlMoveMC = new ItemArray(br);
		control = new ItemArray(br);
		frame = new ItemArray(br);
		movieClipEvent = new ItemArray(br);
		movie = new ItemArray(br);
		movieLinkage = new ItemArray(br);
		stringData = new ItemArray(br);
		lwfLength = br.ReadInt32();
	}
}
