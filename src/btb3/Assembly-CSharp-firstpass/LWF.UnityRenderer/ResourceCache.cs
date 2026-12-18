using System;
using System.Collections.Generic;
using LWF.Format;
using UnityEngine;

namespace LWF.UnityRenderer;

public class ResourceCache
{
	private static ResourceCache s_instance;

	private Func<string, byte[]> m_lwfDataLoader;

	private Func<string, Texture2D> m_textureLoader;

	private Action<Texture2D> m_textureUnloader;

	private Dictionary<string, CacheItem<Data>> m_lwfDataCache;

	private Dictionary<string, CacheItem<TextureContext>> m_textureCache;

	private Dictionary<string, CacheItem<MeshContext>> m_meshCache;

	private Dictionary<string, Shader> m_shaderCache;

	private Dictionary<string, CacheItem<Mesh[]>> m_renderedMeshCache;

	public Dictionary<string, CacheItem<TextureContext>> textureCache => m_textureCache;

	private ResourceCache()
	{
		m_lwfDataCache = new Dictionary<string, CacheItem<Data>>();
		m_textureCache = new Dictionary<string, CacheItem<TextureContext>>();
		m_meshCache = new Dictionary<string, CacheItem<MeshContext>>();
		m_shaderCache = new Dictionary<string, Shader>();
		m_renderedMeshCache = new Dictionary<string, CacheItem<Mesh[]>>();
		SetLoader();
	}

	public static ResourceCache SharedInstance()
	{
		if (s_instance == null)
		{
			s_instance = new ResourceCache();
		}
		return s_instance;
	}

	public void SetLoader(Func<string, byte[]> lwfDataLoader = null, Func<string, Texture2D> textureLoader = null, Action<Texture2D> textureUnloader = null)
	{
		m_lwfDataLoader = lwfDataLoader;
		m_textureLoader = textureLoader;
		m_textureUnloader = textureUnloader;
		if (m_lwfDataLoader == null)
		{
			m_lwfDataLoader = delegate(string filename)
			{
				TextAsset textAsset = (TextAsset)Resources.Load(filename);
				return textAsset.bytes;
			};
		}
		if (m_textureLoader == null)
		{
			m_textureLoader = (string filename) => (Texture2D)Resources.Load(filename);
		}
		if (m_textureUnloader != null)
		{
			return;
		}
		m_textureUnloader = delegate(Texture2D texture)
		{
			if (!Application.isEditor)
			{
				Resources.UnloadAsset(texture);
			}
		};
	}

	public bool IsLWFDataLoaded(string filename)
	{
		CacheItem<Data> value;
		return m_lwfDataCache.TryGetValue(filename, out value);
	}

	public Data LoadLWFData(string filename, Func<string, byte[]> lwfDataLoader = null)
	{
		if (!m_lwfDataCache.TryGetValue(filename, out var value))
		{
			if (lwfDataLoader == null)
			{
				lwfDataLoader = m_lwfDataLoader;
			}
			byte[] array = lwfDataLoader(filename);
			if (array == null)
			{
				return null;
			}
			Data entity = new Data(array);
			value = new CacheItem<Data>(entity);
			m_lwfDataCache[filename] = value;
		}
		value.Ref();
		return value.Entity();
	}

	public void UnloadLWFData(string filename)
	{
		if (m_lwfDataCache.TryGetValue(filename, out var value) && value.Unref() <= 0)
		{
			m_lwfDataCache.Remove(filename);
		}
	}

	public Material LoadTexture(string lwfName, string filename, int format, Func<string, Texture2D> textureLoader = null, Action<Texture2D> textureUnloader = null)
	{
		string key = lwfName + "/" + filename;
		if (!m_textureCache.TryGetValue(key, out var value))
		{
			string text = null;
			text = ((format != 0 && format == 1) ? "LWF/PreMultipliedAlpha" : "LWF/Normal");
			Shader shader = GetShader(text);
			if (textureLoader == null)
			{
				textureLoader = m_textureLoader;
			}
			Material material = new Material(shader);
			material.mainTexture = textureLoader(filename);
			if (material.mainTexture != null)
			{
				material.mainTexture.name = $"LWF/{lwfName}/{filename}";
				material.name = material.mainTexture.name;
			}
			material.color = new UnityEngine.Color(1f, 1f, 1f, 1f);
			TextureContext entity = new TextureContext(material, (textureUnloader != null) ? textureUnloader : m_textureUnloader);
			value = new CacheItem<TextureContext>(entity);
			m_textureCache[key] = value;
		}
		value.Ref();
		return value.Entity().material;
	}

	public void UnloadTexture(string lwfName, string filename)
	{
		string key = lwfName + "/" + filename;
		if (m_textureCache.TryGetValue(key, out var value) && value.Unref() <= 0)
		{
			TextureContext textureContext = value.Entity();
			if (textureContext.material.mainTexture != null)
			{
				textureContext.unloader((Texture2D)textureContext.material.mainTexture);
			}
			UnityEngine.Object.Destroy(textureContext.material);
			m_textureCache.Remove(key);
		}
	}

	public MeshContext LoadMesh(string lwfName, Data data, global::LWF.Format.BitmapEx bitmapEx, int bitmapExId)
	{
		string text = $"{lwfName}/{bitmapExId}";
		if (!m_meshCache.TryGetValue(text, out var value))
		{
			TextureFragment textureFragment = data.textureFragments[bitmapEx.textureFragmentId];
			global::LWF.Format.Texture texture = data.textures[textureFragment.textureId];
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
			float h2 = num8 / texture.scale;
			float x = num3 / texture.scale;
			float y = num4 / texture.scale;
			float x2 = (num3 + num7) / texture.scale;
			float y2 = (num4 + num8) / texture.scale;
			Mesh mesh = new Mesh();
			mesh.name = "LWF/" + text;
			mesh.vertices = new Vector3[4]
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
				mesh.uv = new Vector2[4]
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
				mesh.uv = new Vector2[4]
				{
					new Vector2(x6, y5),
					new Vector2(x5, y5),
					new Vector2(x6, y6),
					new Vector2(x5, y6)
				};
			}
			mesh.triangles = new int[6] { 0, 1, 2, 2, 1, 3 };
			mesh.RecalculateBounds();
			MeshContext entity = new MeshContext(mesh, h2);
			value = new CacheItem<MeshContext>(entity);
			m_meshCache[text] = value;
		}
		value.Ref();
		return value.Entity();
	}

	public void UnloadMesh(string lwfName, int bitmapExId)
	{
		string key = $"{lwfName}/{bitmapExId}";
		if (m_meshCache.TryGetValue(key, out var value) && value.Unref() <= 0)
		{
			UnityEngine.Object.Destroy(value.Entity().mesh);
			m_meshCache.Remove(key);
		}
	}

	public Shader GetShader(string filename)
	{
		if (!m_shaderCache.TryGetValue(filename, out var value))
		{
			value = Shader.Find(filename);
			m_shaderCache[filename] = value;
		}
		return value;
	}

	public Mesh[] AddRenderedMesh(string lwfName, int frames)
	{
		if (!m_renderedMeshCache.TryGetValue(lwfName, out var value))
		{
			value = new CacheItem<Mesh[]>(new Mesh[frames]);
			m_renderedMeshCache[lwfName] = value;
		}
		value.Ref();
		return value.Entity();
	}

	public void DeleteRenderedMesh(string lwfName)
	{
		if (!m_renderedMeshCache.TryGetValue(lwfName, out var value) || value.Unref() > 0)
		{
			return;
		}
		Mesh[] array = value.Entity();
		foreach (Mesh mesh in array)
		{
			if (mesh != null)
			{
				UnityEngine.Object.Destroy(mesh);
			}
		}
		m_renderedMeshCache.Remove(lwfName);
	}

	public void UnloadAll()
	{
		foreach (CacheItem<Mesh[]> value in m_renderedMeshCache.Values)
		{
			Mesh[] array = value.Entity();
			foreach (Mesh mesh in array)
			{
				if (mesh != null)
				{
					UnityEngine.Object.Destroy(mesh);
				}
			}
		}
		m_renderedMeshCache.Clear();
		m_lwfDataCache.Clear();
		foreach (CacheItem<MeshContext> value2 in m_meshCache.Values)
		{
			UnityEngine.Object.Destroy(value2.Entity().mesh);
		}
		m_meshCache.Clear();
		foreach (CacheItem<TextureContext> value3 in m_textureCache.Values)
		{
			TextureContext textureContext = value3.Entity();
			if (textureContext.material.mainTexture != null)
			{
				textureContext.unloader((Texture2D)textureContext.material.mainTexture);
			}
			UnityEngine.Object.Destroy(textureContext.material);
		}
		m_textureCache.Clear();
		m_shaderCache.Clear();
	}

	public string Dump()
	{
		string text = "LWFData:\n";
		foreach (string key in m_lwfDataCache.Keys)
		{
			text = text + "  " + key + "\n";
		}
		text += "Texture:\n";
		foreach (string key2 in m_textureCache.Keys)
		{
			text = text + "  " + key2 + "\n";
		}
		text += "Shader:\n";
		foreach (string key3 in m_shaderCache.Keys)
		{
			text = text + "  " + key3 + "\n";
		}
		return text;
	}
}
