using System;
using LWF.Format;
using LWF.UnityRenderer;
using UnityEngine;

namespace LWF.CombinedMeshRenderer;

public class Factory : global::LWF.UnityRenderer.Factory, IRendererFactory
{
	private BitmapContext[] m_bitmapContexts;

	private BitmapContext[] m_bitmapExContexts;

	public MeshRenderer meshRenderer;

	public MeshFilter meshFilter;

	public CombinedMeshBuffer buffer;

	public Mesh mesh;

	public bool updated;

	public bool premultipliedAlpha;

	private Data data;

	private string textureName;

	private int updateCount;

	private int bitmapCount;

	public Factory(Data d, GameObject gObj, float zOff = 0f, float zR = 1f, int rQOff = 0, Camera cam = null, string texturePrfx = "", string fontPrfx = "", Func<string, Texture2D> textureLdr = null, Action<Texture2D> textureUnldr = null)
		: base(gObj, zOff, zR, rQOff, cam, texturePrfx, fontPrfx, textureLdr, textureUnldr)
	{
		data = d;
		mesh = new Mesh();
		mesh.name = "LWF/" + data.name;
		mesh.MarkDynamic();
		meshFilter = gameObject.AddComponent<MeshFilter>();
		meshFilter.sharedMesh = mesh;
		meshRenderer = gameObject.AddComponent<MeshRenderer>();
		meshRenderer.castShadows = false;
		meshRenderer.receiveShadows = false;
		textureName = texturePrefix + data.textures[0].filename;
		meshRenderer.sharedMaterial = ResourceCache.SharedInstance().LoadTexture(data.name, textureName, data.textures[0].format, textureLoader, textureUnloader);
		if (renderQueueOffset != 0)
		{
			meshRenderer.sharedMaterial.renderQueue += renderQueueOffset;
		}
		premultipliedAlpha = data.textures[0].format == 1;
		buffer = new CombinedMeshBuffer();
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
				global::LWF.Format.BitmapEx bitmapEx = new global::LWF.Format.BitmapEx();
				bitmapEx.matrixId = bitmap.matrixId;
				bitmapEx.textureFragmentId = bitmap.textureFragmentId;
				bitmapEx.u = 0f;
				bitmapEx.v = 0f;
				bitmapEx.w = 1f;
				bitmapEx.h = 1f;
				m_bitmapContexts[i] = new BitmapContext(this, i, data, bitmapEx);
			}
		}
		m_bitmapExContexts = new BitmapContext[data.bitmapExs.Length];
		for (int j = 0; j < data.bitmapExs.Length; j++)
		{
			global::LWF.Format.BitmapEx bitmapEx2 = data.bitmapExs[j];
			if (bitmapEx2.textureFragmentId != -1)
			{
				m_bitmapExContexts[j] = new BitmapContext(this, j, data, bitmapEx2);
			}
		}
	}

	public override void Destruct()
	{
		meshRenderer.sharedMaterial = null;
		ResourceCache.SharedInstance().UnloadTexture(data.name, textureName);
		meshFilter.sharedMesh = null;
		UnityEngine.Object.Destroy(meshRenderer);
		UnityEngine.Object.Destroy(meshFilter);
		UnityEngine.Object.Destroy(mesh);
		base.Destruct();
	}

	public void AddBitmap()
	{
		bitmapCount++;
	}

	public void DeleteBitmap()
	{
		bitmapCount--;
	}

	public override void BeginRender(LWF lwf)
	{
		base.BeginRender(lwf);
		if (buffer.objects == null || buffer.objects.Length != bitmapCount)
		{
			updated = true;
			updateCount = lwf.updateCount;
			buffer.Alloc(bitmapCount);
		}
		else
		{
			buffer.clean = false;
			buffer.changed = false;
			if (updateCount != lwf.updateCount)
			{
				updated = true;
				updateCount = lwf.updateCount;
			}
			else
			{
				updated = false;
			}
		}
		buffer.index = 0;
	}

	public override void EndRender(LWF lwf)
	{
		base.EndRender(lwf);
		if (!updated)
		{
			return;
		}
		if (buffer.index == 0)
		{
			if (mesh.vertices != null && mesh.vertices.Length > 0)
			{
				mesh.Clear(keepVertexLayout: true);
			}
			return;
		}
		if (buffer.changed)
		{
			mesh.Clear(keepVertexLayout: true);
			mesh.vertices = buffer.vertices;
			mesh.uv = buffer.uv;
			mesh.triangles = buffer.triangles;
		}
		else
		{
			mesh.vertices = buffer.vertices;
		}
		mesh.colors32 = buffer.colors32;
		mesh.RecalculateBounds();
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
