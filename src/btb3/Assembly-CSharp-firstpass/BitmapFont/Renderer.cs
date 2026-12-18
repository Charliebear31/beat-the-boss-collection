using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BitmapFont;

public class Renderer
{
	public enum Align
	{
		LEFT,
		RIGHT,
		CENTER
	}

	public enum VerticalAlign
	{
		TOP,
		BOTTOM,
		MIDDLE
	}

	public class compFirst : IComparer<Metric>
	{
		public int Compare(Metric a, Metric b)
		{
			return a.first.CompareTo(b.first);
		}
	}

	public class compSecond : IComparer<Metric>
	{
		public int Compare(Metric a, Metric b)
		{
			return a.second.CompareTo(b.second);
		}
	}

	private class LineContext
	{
		public int vertexBegin;

		public int vertexEnd;

		public float left;

		public float right;

		public LineContext(int vBegin, int vEnd, float l, float r)
		{
			vertexBegin = vBegin;
			vertexEnd = vEnd;
			left = l;
			right = r;
		}
	}

	protected Data mData;

	protected Mesh mMesh;

	protected Material mMaterial;

	protected MaterialPropertyBlock mProperty;

	protected string mName;

	protected string mText;

	protected float mSize;

	protected float mWidth;

	protected float mHeight;

	protected float mLineSpacing;

	protected float mLetterSpacing;

	protected float mTabSpacing;

	protected float mLeftMargin;

	protected float mRightMargin;

	protected float mAsciiSpaceAdvance;

	protected float mNonAsciiSpaceAdvance;

	protected Align mAlign;

	protected VerticalAlign mVerticalAlign;

	protected bool mEmpty;

	public Mesh mesh => mMesh;

	public Material material => mMaterial;

	public Renderer()
	{
	}

	public Renderer(string fontName, float size = 0f, float width = 0f, float height = 0f, Align align = Align.LEFT, VerticalAlign verticalAlign = VerticalAlign.TOP, float spaceAdvance = 0.25f, float lineSpacing = 1f, float letterSpacing = 0f, float tabSpacing = 4f, float leftMargin = 0f, float rightMargin = 0f)
	{
		Init(fontName, size, width, height, align, verticalAlign, spaceAdvance, lineSpacing, letterSpacing, tabSpacing, leftMargin, rightMargin);
	}

	public void Init(string fontName, float size = 0f, float width = 0f, float height = 0f, Align align = Align.LEFT, VerticalAlign verticalAlign = VerticalAlign.TOP, float spaceAdvance = 0.25f, float lineSpacing = 1f, float letterSpacing = 0f, float tabSpacing = 4f, float leftMargin = 0f, float rightMargin = 0f)
	{
		ResourceCache resourceCache = ResourceCache.SharedInstance();
		mName = fontName;
		mData = resourceCache.LoadData(mName);
		string text = Path.GetDirectoryName(mName);
		if (text.Length > 0)
		{
			text += "/";
		}
		mMaterial = resourceCache.LoadTexture(text + mData.textureName);
		mMesh = new Mesh();
		mMesh.name = "BitmapFont";
		mProperty = new MaterialPropertyBlock();
		Metric metric = SearchMetric('M');
		Metric metric2 = SearchMetric('M');
		mSize = size;
		mAlign = align;
		mVerticalAlign = verticalAlign;
		mWidth = width;
		mHeight = height;
		mLetterSpacing = letterSpacing * mSize;
		mAsciiSpaceAdvance = mLetterSpacing + (metric?.advance ?? 1f) * spaceAdvance * mSize;
		mNonAsciiSpaceAdvance = mLetterSpacing + (metric2?.advance ?? 1f) * spaceAdvance * mSize;
		mTabSpacing = mAsciiSpaceAdvance * tabSpacing;
		mLineSpacing = lineSpacing * mSize;
		mLeftMargin = leftMargin * mSize;
		mRightMargin = rightMargin * mSize;
		mEmpty = true;
	}

	public void Destruct()
	{
		if (mName != null)
		{
			ResourceCache resourceCache = ResourceCache.SharedInstance();
			resourceCache.UnloadTexture(mData.textureName);
			resourceCache.UnloadData(mName);
			UnityEngine.Object.Destroy(mMesh);
			mName = null;
		}
	}

	protected virtual Metric SearchMetric(char c)
	{
		Metric[] metrics = mData.metrics;
		byte b = (byte)((int)c >> 8);
		byte b2 = (byte)(c & 0xFFu);
		short num = mData.indecies[b];
		int num2 = num + b2;
		if (num2 < 0)
		{
			return null;
		}
		if (num2 >= mData.header.metricCount)
		{
			num2 = mData.header.metricCount - 1;
		}
		Metric metric = new Metric();
		if (b != metrics[num2].first)
		{
			if (num < 0)
			{
				num = 0;
			}
			metric.first = b;
			num2 = Array.BinarySearch(metrics, num, num2 - num + 1, metric, new compFirst());
			if (num2 < 0 || b != metrics[num2].first)
			{
				return null;
			}
		}
		if (b2 != metrics[num2].second)
		{
			int num3 = num2 - metrics[num2].prevNum;
			int num4 = num2 + metrics[num2].nextNum;
			metric.second = b2;
			num2 = Array.BinarySearch(metrics, num3, num4 - num3 + 1, metric, new compSecond());
		}
		if (num2 < 0 || metrics[num2].second != b2)
		{
			return null;
		}
		return metrics[num2];
	}

	public virtual bool SetText(string text, Color color)
	{
		Color[] array = new Color[text.Length];
		for (int i = 0; i < text.Length; i++)
		{
			array[i] = color;
		}
		return SetText(text, array);
	}

	private static bool IsAscii(char c)
	{
		return c >= '!' && c <= '~';
	}

	private void FeedLine(List<LineContext> lines, ref int vertexBegin, int vertexEnd, ref float left, ref float right)
	{
		lines.Add(new LineContext(vertexBegin, vertexEnd, left, right));
		vertexBegin = vertexEnd;
		left = mWidth;
		right = 0f;
	}

	public virtual bool SetText(string text, Color[] colors)
	{
		bool result = true;
		mText = text;
		if (text == null || text.Length == 0)
		{
			mEmpty = true;
			mMesh.Clear();
			return result;
		}
		mEmpty = false;
		int length = text.Length;
		Vector3[] array = new Vector3[length * 4];
		Vector2[] array2 = new Vector2[length * 4];
		int[] array3 = new int[length * 6];
		Color32[] array4 = new Color32[length * 4];
		float num = mSize / (float)mData.header.fontSize;
		float num2 = mLeftMargin;
		float num3 = (0f - (float)mData.header.fontAscent) * num;
		float num4 = mData.header.sheetWidth;
		float num5 = mData.header.sheetHeight;
		int num6 = -1;
		int num7 = -1;
		int vertexBegin = 0;
		float left = mWidth;
		float right = 0f;
		float num8 = mHeight;
		float num9 = 0f;
		List<LineContext> list = new List<LineContext>();
		for (int i = 0; i < text.Length; i++)
		{
			char c = text[i];
			switch (c)
			{
			case '\n':
				num2 = mLeftMargin;
				num3 -= mLineSpacing;
				num6 = -1;
				FeedLine(list, ref vertexBegin, i, ref left, ref right);
				continue;
			case ' ':
				num2 += mAsciiSpaceAdvance;
				num6 = -1;
				continue;
			case '\t':
				num2 += mTabSpacing;
				num6 = -1;
				continue;
			case '\u3000':
				num2 += mNonAsciiSpaceAdvance;
				num6 = -1;
				continue;
			}
			if (IsAscii(c))
			{
				if (num6 == -1)
				{
					num6 = i;
				}
			}
			else
			{
				num6 = -1;
			}
			Metric metric = SearchMetric(c);
			if (metric == null)
			{
				result = false;
				continue;
			}
			float num10 = metric.advance * mSize + mLetterSpacing;
			float num11 = num2 + num10;
			if (mWidth != 0f && num11 > mWidth - mRightMargin)
			{
				int num12 = num6;
				num6 = -1;
				num2 = mLeftMargin;
				num3 -= mLineSpacing;
				if (num12 != -1 && IsAscii(c))
				{
					int num13 = num12 - 1;
					if (num7 != num13)
					{
						i = num13;
						num7 = i;
						right = array[(i - 1) * 4].x;
						FeedLine(list, ref vertexBegin, i, ref left, ref right);
						continue;
					}
				}
				else
				{
					FeedLine(list, ref vertexBegin, i, ref left, ref right);
				}
			}
			float num14 = num2 + (float)metric.bearingX * num;
			float num15 = num14 + (float)(int)metric.width * num;
			float num16 = num3 + (float)metric.bearingY * num;
			float num17 = num16 - (float)(int)metric.height * num;
			if (left > num14)
			{
				left = num14;
			}
			if (right < num15)
			{
				right = num15;
			}
			if (num8 > num16)
			{
				num8 = num16;
			}
			if (num9 < num17)
			{
				num9 = num17;
			}
			num2 += num10;
			float num18 = 2f * num4;
			float num19 = (float)(2 * metric.u + 1) / num18;
			float x = num19 + (float)(metric.width * 2 - 2) / num18;
			float num20 = 2f * num5;
			float num21 = (2f * (num5 - (float)metric.v) + 1f) / num20;
			float y = num21 - (float)(metric.height * 2 + 2) / num20;
			int num22 = i * 4;
			ref Vector3 reference = ref array[num22];
			reference = new Vector3(num15, num16, 0f);
			ref Vector3 reference2 = ref array[num22 + 1];
			reference2 = new Vector3(num15, num17, 0f);
			ref Vector3 reference3 = ref array[num22 + 2];
			reference3 = new Vector3(num14, num16, 0f);
			ref Vector3 reference4 = ref array[num22 + 3];
			reference4 = new Vector3(num14, num17, 0f);
			ref Vector2 reference5 = ref array2[num22];
			reference5 = new Vector2(x, num21);
			ref Vector2 reference6 = ref array2[num22 + 1];
			reference6 = new Vector2(x, y);
			ref Vector2 reference7 = ref array2[num22 + 2];
			reference7 = new Vector2(num19, num21);
			ref Vector2 reference8 = ref array2[num22 + 3];
			reference8 = new Vector2(num19, y);
			int num23 = i * 6;
			array3[num23] = num22;
			array3[num23 + 1] = 1 + num22;
			array3[num23 + 2] = 2 + num22;
			array3[num23 + 3] = 2 + num22;
			array3[num23 + 4] = 1 + num22;
			array3[num23 + 5] = 3 + num22;
			for (int j = 0; j < 4; j++)
			{
				ref Color32 reference9 = ref array4[num22 + j];
				reference9 = colors[i];
			}
		}
		FeedLine(list, ref vertexBegin, text.Length, ref left, ref right);
		if (mWidth != 0f && mAlign != 0)
		{
			foreach (LineContext item in list)
			{
				float num24 = item.right - item.left;
				float num25 = ((mAlign != Align.CENTER) ? (mWidth - mRightMargin - num24) : ((mWidth - mRightMargin - num24) / 2f));
				for (int k = item.vertexBegin; k < item.vertexEnd; k++)
				{
					for (int l = 0; l < 4; l++)
					{
						array[k * 4 + l].x += num25;
					}
				}
			}
		}
		if (mHeight != 0f && mVerticalAlign != 0)
		{
			float num26 = num9 - num8;
			float num27 = ((mVerticalAlign != VerticalAlign.MIDDLE) ? (mHeight - num26) : ((mHeight - num26) / 2f));
			for (int m = 0; m < array.Length; m++)
			{
				array[m].y -= num27;
			}
		}
		mMesh.Clear();
		mMesh.vertices = array;
		mMesh.uv = array2;
		mMesh.triangles = array3;
		mMesh.colors32 = array4;
		mMesh.RecalculateBounds();
		return result;
	}

	public virtual string GetText()
	{
		return mText;
	}

	public virtual void Render(Matrix4x4 matrix, Camera camera = null)
	{
		if (!mEmpty)
		{
			Graphics.DrawMesh(mMesh, matrix, mMaterial, 0, camera);
		}
	}

	public virtual void Render(Matrix4x4 matrix, Color multColor, int layer = 0, Camera camera = null)
	{
		if (!mEmpty)
		{
			mProperty.Clear();
			mProperty.SetColor("_Color", multColor);
			Graphics.DrawMesh(mMesh, matrix, mMaterial, layer, camera, 0, mProperty);
		}
	}
}
