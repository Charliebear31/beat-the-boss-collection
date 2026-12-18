using System;
using UnityEngine;

namespace LWF.UnityRenderer;

public class ISystemFontRenderer
{
	public enum Style
	{
		NORMAL,
		BOLD,
		ITALIC,
		BOLD_ITALIC
	}

	public enum Align
	{
		LEFT,
		CENTER,
		RIGHT
	}

	public enum VerticalAlign
	{
		TOP,
		MIDDLE,
		BOTTOM
	}

	public class Parameter
	{
		public float mSize;

		public float mWidth;

		public float mHeight;

		public Style mStyle;

		public Align mAlign;

		public VerticalAlign mVerticalAlign;

		public float mLineSpacing;

		public float mLetterSpacing;

		public float mLeftMargin;

		public float mRightMargin;

		public Parameter(float size, float width, float height, Style style, Align align, VerticalAlign verticalAlign, float lineSpacing, float letterSpacing, float leftMargin, float rightMargin)
		{
			mSize = size;
			mWidth = width;
			mHeight = height;
			mStyle = style;
			mAlign = align;
			mVerticalAlign = verticalAlign;
			mLineSpacing = lineSpacing;
			mLetterSpacing = letterSpacing;
			mLeftMargin = leftMargin;
			mRightMargin = rightMargin;
		}
	}

	private static Func<ISystemFontRenderer> s_constructor;

	public static void SetConstructor(Func<ISystemFontRenderer> c)
	{
		s_constructor = c;
	}

	public static ISystemFontRenderer Construct()
	{
		return s_constructor();
	}

	public virtual void Init(float size, float width, float height, Style style, Align align, VerticalAlign verticalAlign, float lineSpacing, float letterSpacing, float leftMargin, float rightMargin)
	{
	}

	public virtual void Destruct()
	{
	}

	public virtual bool SetText(string text, UnityEngine.Color color)
	{
		return false;
	}

	public virtual string GetText()
	{
		return null;
	}

	public virtual void Render(Matrix4x4 matrix, int layer = 0, Camera camera = null)
	{
	}

	public virtual void Render(Matrix4x4 matrix, UnityEngine.Color multColor, int layer = 0, Camera camera = null)
	{
	}
}
