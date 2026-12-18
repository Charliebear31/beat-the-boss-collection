using BitmapFont;
using LWF.Format;
using UnityEngine;

namespace LWF.UnityRenderer;

public class TextContext
{
	public Factory factory;

	public GameObject parent;

	public BitmapFont.Renderer bitmapFontRenderer;

	public ISystemFontRenderer systemFontRenderer;

	public ISystemFontRenderer.Parameter systemFontRendererParameter;

	public UnityEngine.Color color;

	public TextContext(Factory f, GameObject p, Data data, int objectId)
	{
		factory = f;
		parent = p;
		global::LWF.Format.Text text = data.texts[objectId];
		TextProperty textProperty = data.textProperties[text.textPropertyId];
		global::LWF.Format.Font font = data.fonts[textProperty.fontId];
		color = factory.ConvertColor(data.colors[text.colorId]);
		string text2 = data.strings[font.stringId];
		string fontName = factory.fontPrefix + text2;
		float num = textProperty.fontHeight;
		float width = text.width;
		float height = text.height;
		float lineSpacing = 1f + (float)textProperty.leading / num;
		float letterspacing = font.letterspacing;
		float tabSpacing = 4f;
		float leftMargin = (float)textProperty.leftMargin / num;
		float rightMargin = (float)textProperty.rightMargin / num;
		if (text2.StartsWith("_"))
		{
			systemFontRendererParameter = new ISystemFontRenderer.Parameter(num, width, height, text2 switch
			{
				"_bold" => ISystemFontRenderer.Style.BOLD, 
				"_italic" => ISystemFontRenderer.Style.ITALIC, 
				"_bold_italic" => ISystemFontRenderer.Style.BOLD_ITALIC, 
				_ => ISystemFontRenderer.Style.NORMAL, 
			}, (textProperty.align & 3) switch
			{
				1 => ISystemFontRenderer.Align.RIGHT, 
				2 => ISystemFontRenderer.Align.CENTER, 
				_ => ISystemFontRenderer.Align.LEFT, 
			}, (textProperty.align & 0xC) switch
			{
				4 => ISystemFontRenderer.VerticalAlign.BOTTOM, 
				8 => ISystemFontRenderer.VerticalAlign.MIDDLE, 
				_ => ISystemFontRenderer.VerticalAlign.TOP, 
			}, lineSpacing, letterspacing, leftMargin, rightMargin);
			systemFontRenderer = ISystemFontRenderer.Construct();
		}
		else
		{
			bitmapFontRenderer = new BitmapFont.Renderer(fontName, num, width, height, (textProperty.align & 3) switch
			{
				1 => BitmapFont.Renderer.Align.RIGHT, 
				2 => BitmapFont.Renderer.Align.CENTER, 
				_ => BitmapFont.Renderer.Align.LEFT, 
			}, (textProperty.align & 0xC) switch
			{
				4 => BitmapFont.Renderer.VerticalAlign.BOTTOM, 
				8 => BitmapFont.Renderer.VerticalAlign.MIDDLE, 
				_ => BitmapFont.Renderer.VerticalAlign.TOP, 
			}, 0.25f, lineSpacing, letterspacing, tabSpacing, leftMargin, rightMargin);
		}
	}

	public void Destruct()
	{
		if (systemFontRenderer != null)
		{
			systemFontRenderer.Destruct();
		}
		if (bitmapFontRenderer != null)
		{
			bitmapFontRenderer.Destruct();
		}
	}

	public void SetText(string text)
	{
		if (bitmapFontRenderer != null)
		{
			bitmapFontRenderer.SetText(text, color);
		}
		if (systemFontRenderer != null)
		{
			systemFontRenderer.SetText(text, color);
		}
	}

	public void Render(Matrix4x4 m, UnityEngine.Color colorMult, int layer, Camera camera)
	{
		if (bitmapFontRenderer != null)
		{
			bitmapFontRenderer.Render(m, colorMult, layer, camera);
		}
		if (systemFontRenderer != null)
		{
			systemFontRenderer.Render(m, colorMult, layer, camera);
		}
	}
}
