using LWF.Format;
using UnityEngine;

namespace LWF.CombinedMeshRenderer;

public class BitmapContext
{
	public Factory factory;

	public int objectId;

	public Vector3[] vertices;

	public Vector2[] uv;

	public int[] triangles;

	public float height;

	public Constant format;

	public BitmapContext(Factory f, int objId, Data data, global::LWF.Format.BitmapEx bitmapEx)
	{
		factory = f;
		TextureFragment textureFragment = data.textureFragments[bitmapEx.textureFragmentId];
		global::LWF.Format.Texture texture = data.textures[textureFragment.textureId];
		objectId = objId;
		format = (Constant)texture.format;
		float num = texture.width;
		float num2 = texture.height;
		float num3 = textureFragment.x;
		float num4 = 0f - (float)textureFragment.y;
		float num5 = textureFragment.u;
		float num6 = num2 - (float)textureFragment.v;
		float num7 = textureFragment.w;
		float num8 = textureFragment.h;
		float num9 = bitmapEx.u * num7;
		float num10 = bitmapEx.v * num8;
		float w = bitmapEx.w;
		float h = bitmapEx.h;
		num3 += num9;
		num4 += num10;
		num5 += num9;
		num6 += num10;
		num7 *= w;
		num8 *= h;
		height = num8 / texture.scale;
		float x = num3 / texture.scale;
		float y = num4 / texture.scale;
		float x2 = (num3 + num7) / texture.scale;
		float y2 = (num4 + num8) / texture.scale;
		vertices = new Vector3[4]
		{
			new Vector3(x2, y2, 0f),
			new Vector3(x2, y, 0f),
			new Vector3(x, y2, 0f),
			new Vector3(x, y, 0f)
		};
		if (textureFragment.rotated == 0)
		{
			float x3 = num5 / num;
			float y3 = (num6 - num8) / num2;
			float x4 = (num5 + num7) / num;
			float y4 = num6 / num2;
			uv = new Vector2[4]
			{
				new Vector2(x4, y4),
				new Vector2(x4, y3),
				new Vector2(x3, y4),
				new Vector2(x3, y3)
			};
		}
		else
		{
			float x5 = num5 / num;
			float y5 = (num6 - num7) / num2;
			float x6 = (num5 + num8) / num;
			float y6 = num6 / num2;
			uv = new Vector2[4]
			{
				new Vector2(x6, y5),
				new Vector2(x5, y5),
				new Vector2(x6, y6),
				new Vector2(x5, y6)
			};
		}
		triangles = new int[6] { 0, 1, 2, 2, 1, 3 };
	}
}
