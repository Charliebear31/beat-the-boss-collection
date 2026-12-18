using System;
using LWF.Format;
using LWF.UnityRenderer;
using UnityEngine;

namespace LWF.DrawMeshRenderer;

public class Factory : global::LWF.UnityRenderer.Factory, IRendererFactory
{
	private BitmapContext[] m_bitmapContexts;

	private BitmapContext[] m_bitmapExContexts;

	public Factory(Data data, GameObject gObj, float zOff = 0f, float zR = 1f, int rQOff = 0, Camera cam = null, string texturePrfx = "", string fontPrfx = "", Func<string, Texture2D> textureLdr = null, Action<Texture2D> textureUnldr = null)
		: base(gObj, zOff, zR, rQOff, cam, texturePrfx, fontPrfx, textureLdr, textureUnldr)
	{
		CreateBitmapContexts(data);
	}

	private void CreateBitmapContexts(Data data)
	{
		m_bitmapContexts = new BitmapContext[data.bitmaps.Length];
		for (int i = 0; i < data.bitmaps.Length; i++)
		{
			global::LWF.Format.Bitmap bitmap = data.bitmaps[i];
			if (bitmap.textureFragmentId != -1)
			{
				int bitmapExId = -i - 1;
				global::LWF.Format.BitmapEx bitmapEx = new global::LWF.Format.BitmapEx();
				bitmapEx.matrixId = bitmap.matrixId;
				bitmapEx.textureFragmentId = bitmap.textureFragmentId;
				bitmapEx.u = 0f;
				bitmapEx.v = 0f;
				bitmapEx.w = 1f;
				bitmapEx.h = 1f;
				m_bitmapContexts[i] = new BitmapContext(this, data, bitmapEx, bitmapExId);
			}
		}
		m_bitmapExContexts = new BitmapContext[data.bitmapExs.Length];
		for (int j = 0; j < data.bitmapExs.Length; j++)
		{
			global::LWF.Format.BitmapEx bitmapEx2 = data.bitmapExs[j];
			if (bitmapEx2.textureFragmentId != -1)
			{
				m_bitmapExContexts[j] = new BitmapContext(this, data, bitmapEx2, j);
			}
		}
	}

	public override void Destruct()
	{
		for (int i = 0; i < m_bitmapContexts.Length; i++)
		{
			if (m_bitmapContexts[i] != null)
			{
				m_bitmapContexts[i].Destruct();
			}
		}
		for (int j = 0; j < m_bitmapExContexts.Length; j++)
		{
			if (m_bitmapExContexts[j] != null)
			{
				m_bitmapExContexts[j].Destruct();
			}
		}
		base.Destruct();
	}

	public override Renderer ConstructBitmap(LWF lwf, int objectId, Bitmap bitmap)
	{
		return new BitmapRenderer(lwf, m_bitmapContexts[objectId]);
	}

	public override Renderer ConstructBitmapEx(LWF lwf, int objectId, BitmapEx bitmapEx)
	{
		return new BitmapRenderer(lwf, m_bitmapExContexts[objectId]);
	}

	public override TextRenderer ConstructText(LWF lwf, int objectId, Text text)
	{
		return new UnityTextRenderer(lwf, objectId);
	}
}
