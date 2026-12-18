using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LWF.Format;

namespace LWF;

public class Data
{
	public Header header;

	public Translate[] translates;

	public Matrix[] matrices;

	public Color[] colors;

	public AlphaTransform[] alphaTransforms;

	public ColorTransform[] colorTransforms;

	public global::LWF.Format.Object[] objects;

	public Texture[] textures;

	public TextureFragment[] textureFragments;

	public global::LWF.Format.Bitmap[] bitmaps;

	public global::LWF.Format.BitmapEx[] bitmapExs;

	public Font[] fonts;

	public TextProperty[] textProperties;

	public global::LWF.Format.Text[] texts;

	public ParticleData[] particleDatas;

	public global::LWF.Format.Particle[] particles;

	public global::LWF.Format.ProgramObject[] programObjects;

	public GraphicObject[] graphicObjects;

	public global::LWF.Format.Graphic[] graphics;

	public int[][] animations;

	public ButtonCondition[] buttonConditions;

	public global::LWF.Format.Button[] buttons;

	public Label[] labels;

	public InstanceName[] instanceNames;

	public Event[] events;

	public Place[] places;

	public ControlMoveM[] controlMoveMs;

	public ControlMoveC[] controlMoveCs;

	public ControlMoveMC[] controlMoveMCs;

	public Control[] controls;

	public Frame[] frames;

	public MovieClipEvent[] movieClipEvents;

	public global::LWF.Format.Movie[] movies;

	public MovieLinkage[] movieLinkages;

	public string[] strings;

	public Dictionary<string, int> stringMap;

	public Dictionary<int, int> instanceNameMap;

	public Dictionary<int, int> eventMap;

	public Dictionary<int, int> movieLinkageMap;

	public Dictionary<int, int> movieLinkageNameMap;

	public Dictionary<int, int> programObjectMap;

	public Dictionary<int, int>[] labelMap;

	public string name => strings[header.nameStringId];

	public bool useScript => (header.option & 1) != 0;

	public bool useTextureAtlas => (header.option & 2) != 0;

	public Data(byte[] bytes)
	{
		if (bytes.Length < 324)
		{
			return;
		}
		Stream input = new MemoryStream(bytes);
		BinaryReader binaryReader = new BinaryReader(input);
		header = new Header(binaryReader);
		if (!Check())
		{
			return;
		}
		byte[] bytes2 = binaryReader.ReadBytes(header.stringBytes.length);
		byte[] bytes3 = binaryReader.ReadBytes(header.animationBytes.length);
		translates = new Translate[header.translate.length];
		for (int i = 0; i < translates.Length; i++)
		{
			translates[i] = new Translate(binaryReader);
		}
		matrices = new Matrix[header.matrix.length];
		for (int j = 0; j < matrices.Length; j++)
		{
			matrices[j] = new Matrix(binaryReader);
		}
		colors = new Color[header.color.length];
		for (int k = 0; k < colors.Length; k++)
		{
			colors[k] = new Color(binaryReader);
		}
		alphaTransforms = new AlphaTransform[header.alphaTransform.length];
		for (int l = 0; l < alphaTransforms.Length; l++)
		{
			alphaTransforms[l] = new AlphaTransform(binaryReader);
		}
		colorTransforms = new ColorTransform[header.colorTransform.length];
		for (int m = 0; m < colorTransforms.Length; m++)
		{
			colorTransforms[m] = new ColorTransform(binaryReader);
		}
		objects = new global::LWF.Format.Object[header.objectData.length];
		for (int n = 0; n < objects.Length; n++)
		{
			objects[n] = new global::LWF.Format.Object(binaryReader);
		}
		textures = new Texture[header.texture.length];
		for (int num = 0; num < textures.Length; num++)
		{
			textures[num] = new Texture(binaryReader);
		}
		textureFragments = new TextureFragment[header.textureFragment.length];
		for (int num2 = 0; num2 < textureFragments.Length; num2++)
		{
			textureFragments[num2] = new TextureFragment(binaryReader);
		}
		bitmaps = new global::LWF.Format.Bitmap[header.bitmap.length];
		for (int num3 = 0; num3 < bitmaps.Length; num3++)
		{
			bitmaps[num3] = new global::LWF.Format.Bitmap(binaryReader);
		}
		bitmapExs = new global::LWF.Format.BitmapEx[header.bitmapEx.length];
		for (int num4 = 0; num4 < bitmapExs.Length; num4++)
		{
			bitmapExs[num4] = new global::LWF.Format.BitmapEx(binaryReader);
		}
		fonts = new Font[header.font.length];
		for (int num5 = 0; num5 < fonts.Length; num5++)
		{
			fonts[num5] = new Font(binaryReader);
		}
		textProperties = new TextProperty[header.textProperty.length];
		for (int num6 = 0; num6 < textProperties.Length; num6++)
		{
			textProperties[num6] = new TextProperty(binaryReader);
		}
		texts = new global::LWF.Format.Text[header.text.length];
		for (int num7 = 0; num7 < texts.Length; num7++)
		{
			texts[num7] = new global::LWF.Format.Text(binaryReader);
		}
		particleDatas = new ParticleData[header.particleData.length];
		for (int num8 = 0; num8 < particleDatas.Length; num8++)
		{
			particleDatas[num8] = new ParticleData(binaryReader);
		}
		particles = new global::LWF.Format.Particle[header.particle.length];
		for (int num9 = 0; num9 < particles.Length; num9++)
		{
			particles[num9] = new global::LWF.Format.Particle(binaryReader);
		}
		programObjects = new global::LWF.Format.ProgramObject[header.programObject.length];
		for (int num10 = 0; num10 < programObjects.Length; num10++)
		{
			programObjects[num10] = new global::LWF.Format.ProgramObject(binaryReader);
		}
		graphicObjects = new GraphicObject[header.graphicObject.length];
		for (int num11 = 0; num11 < graphicObjects.Length; num11++)
		{
			graphicObjects[num11] = new GraphicObject(binaryReader);
		}
		graphics = new global::LWF.Format.Graphic[header.graphic.length];
		for (int num12 = 0; num12 < graphics.Length; num12++)
		{
			graphics[num12] = new global::LWF.Format.Graphic(binaryReader);
		}
		global::LWF.Format.Animation[] array = new global::LWF.Format.Animation[header.animation.length];
		for (int num13 = 0; num13 < array.Length; num13++)
		{
			array[num13] = new global::LWF.Format.Animation(binaryReader);
		}
		buttonConditions = new ButtonCondition[header.buttonCondition.length];
		for (int num14 = 0; num14 < buttonConditions.Length; num14++)
		{
			buttonConditions[num14] = new ButtonCondition(binaryReader);
		}
		buttons = new global::LWF.Format.Button[header.button.length];
		for (int num15 = 0; num15 < buttons.Length; num15++)
		{
			buttons[num15] = new global::LWF.Format.Button(binaryReader);
		}
		labels = new Label[header.label.length];
		for (int num16 = 0; num16 < labels.Length; num16++)
		{
			labels[num16] = new Label(binaryReader);
		}
		instanceNames = new InstanceName[header.instanceName.length];
		for (int num17 = 0; num17 < instanceNames.Length; num17++)
		{
			instanceNames[num17] = new InstanceName(binaryReader);
		}
		events = new Event[header.eventData.length];
		for (int num18 = 0; num18 < events.Length; num18++)
		{
			events[num18] = new Event(binaryReader);
		}
		places = new Place[header.place.length];
		for (int num19 = 0; num19 < places.Length; num19++)
		{
			places[num19] = new Place(binaryReader);
		}
		controlMoveMs = new ControlMoveM[header.controlMoveM.length];
		for (int num20 = 0; num20 < controlMoveMs.Length; num20++)
		{
			controlMoveMs[num20] = new ControlMoveM(binaryReader);
		}
		controlMoveCs = new ControlMoveC[header.controlMoveC.length];
		for (int num21 = 0; num21 < controlMoveCs.Length; num21++)
		{
			controlMoveCs[num21] = new ControlMoveC(binaryReader);
		}
		controlMoveMCs = new ControlMoveMC[header.controlMoveMC.length];
		for (int num22 = 0; num22 < controlMoveMCs.Length; num22++)
		{
			controlMoveMCs[num22] = new ControlMoveMC(binaryReader);
		}
		controls = new Control[header.control.length];
		for (int num23 = 0; num23 < controls.Length; num23++)
		{
			controls[num23] = new Control(binaryReader);
		}
		frames = new Frame[header.frame.length];
		for (int num24 = 0; num24 < frames.Length; num24++)
		{
			frames[num24] = new Frame(binaryReader);
		}
		movieClipEvents = new MovieClipEvent[header.movieClipEvent.length];
		for (int num25 = 0; num25 < movieClipEvents.Length; num25++)
		{
			movieClipEvents[num25] = new MovieClipEvent(binaryReader);
		}
		movies = new global::LWF.Format.Movie[header.movie.length];
		for (int num26 = 0; num26 < movies.Length; num26++)
		{
			movies[num26] = new global::LWF.Format.Movie(binaryReader);
		}
		movieLinkages = new MovieLinkage[header.movieLinkage.length];
		for (int num27 = 0; num27 < movieLinkages.Length; num27++)
		{
			movieLinkages[num27] = new MovieLinkage(binaryReader);
		}
		String[] array2 = new String[header.stringData.length];
		for (int num28 = 0; num28 < array2.Length; num28++)
		{
			array2[num28] = new String(binaryReader);
		}
		animations = new int[array.Length][];
		for (int num29 = 0; num29 < array.Length; num29++)
		{
			animations[num29] = ReadAnimation(bytes3, array[num29].animationOffset, array[num29].animationLength);
		}
		strings = new string[array2.Length];
		for (int num30 = 0; num30 < array2.Length; num30++)
		{
			strings[num30] = Encoding.UTF8.GetString(bytes2, array2[num30].stringOffset, array2[num30].stringLength);
		}
		stringMap = new Dictionary<string, int>();
		for (int num31 = 0; num31 < strings.Length; num31++)
		{
			stringMap[strings[num31]] = num31;
		}
		instanceNameMap = new Dictionary<int, int>();
		for (int num32 = 0; num32 < instanceNames.Length; num32++)
		{
			instanceNameMap[instanceNames[num32].stringId] = num32;
		}
		eventMap = new Dictionary<int, int>();
		for (int num33 = 0; num33 < events.Length; num33++)
		{
			eventMap[events[num33].stringId] = num33;
		}
		movieLinkageMap = new Dictionary<int, int>();
		movieLinkageNameMap = new Dictionary<int, int>();
		for (int num34 = 0; num34 < movieLinkages.Length; num34++)
		{
			movieLinkageMap[movieLinkages[num34].stringId] = num34;
			movieLinkageNameMap[movieLinkages[num34].movieId] = movieLinkages[num34].stringId;
		}
		programObjectMap = new Dictionary<int, int>();
		for (int num35 = 0; num35 < programObjects.Length; num35++)
		{
			programObjectMap[programObjects[num35].stringId] = num35;
		}
		labelMap = new Dictionary<int, int>[movies.Length];
		for (int num36 = 0; num36 < movies.Length; num36++)
		{
			global::LWF.Format.Movie movie = movies[num36];
			int labelOffset = movie.labelOffset;
			Dictionary<int, int> dictionary = new Dictionary<int, int>();
			for (int num37 = 0; num37 < movie.labels; num37++)
			{
				Label label = labels[labelOffset + num37];
				dictionary[label.stringId] = label.frameNo;
			}
			labelMap[num36] = dictionary;
		}
		for (int num38 = 0; num38 < textures.Length; num38++)
		{
			textures[num38].SetFilename(this);
		}
		for (int num39 = 0; num39 < textureFragments.Length; num39++)
		{
			textureFragments[num39].SetFilename(this);
		}
	}

	public bool Check()
	{
		if (header != null && header.id0 == 76 && header.id1 == 87 && header.id2 == 70 && header.id3 == 0 && header.formatVersion0 == 18 && header.formatVersion1 == 16 && header.formatVersion2 == 16)
		{
			return true;
		}
		return false;
	}

	public bool ReplaceTexture(int index, TextureReplacement textureReplacement)
	{
		if (index < 0 || index >= textures.Length)
		{
			return false;
		}
		textures[index] = textureReplacement;
		return true;
	}

	public bool ReplaceTextureFragment(int index, TextureFragmentReplacement textureFragmentReplacement)
	{
		if (index < 0 || index >= textureFragments.Length)
		{
			return false;
		}
		textureFragments[index] = textureFragmentReplacement;
		return true;
	}

	private int[] ReadAnimation(byte[] bytes, int offset, int length)
	{
		Stream input = new MemoryStream(bytes, offset, length);
		BinaryReader binaryReader = new BinaryReader(input);
		ArrayList arrayList = new ArrayList();
		while (true)
		{
			byte b = binaryReader.ReadByte();
			arrayList.Add((int)b);
			switch ((Animation)b)
			{
			case Animation.GOTOFRAME:
			case Animation.GOTOLABEL:
			case Animation.EVENT:
			case Animation.CALL:
				arrayList.Add(binaryReader.ReadInt32());
				break;
			case Animation.SETTARGET:
			{
				int num = binaryReader.ReadInt32();
				arrayList.Add(num);
				for (int i = 0; i < num; i++)
				{
					int num2 = binaryReader.ReadInt32();
					arrayList.Add(num2);
				}
				break;
			}
			case Animation.END:
				return (int[])arrayList.ToArray(typeof(int));
			}
		}
	}
}
