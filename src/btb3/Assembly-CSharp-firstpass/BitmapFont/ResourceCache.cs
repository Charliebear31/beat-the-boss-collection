using System;
using System.Collections.Generic;
using UnityEngine;

namespace BitmapFont;

public class ResourceCache
{
	private static ResourceCache s_instance;

	private Func<string, byte[]> m_dataLoader;

	private Func<string, Texture2D> m_textureLoader;

	private Action<Texture2D> m_textureUnloader;

	private Dictionary<string, CacheItem<Data>> m_dataCache;

	private Dictionary<string, CacheItem<Material>> m_textureCache;

	private Dictionary<string, Shader> m_shaderCache;

	private ResourceCache()
	{
		m_dataCache = new Dictionary<string, CacheItem<Data>>();
		m_textureCache = new Dictionary<string, CacheItem<Material>>();
		m_shaderCache = new Dictionary<string, Shader>();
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

	public void SetLoader(Func<string, byte[]> dataLoader = null, Func<string, Texture2D> textureLoader = null, Action<Texture2D> textureUnloader = null)
	{
		m_dataLoader = dataLoader;
		m_textureLoader = textureLoader;
		m_textureUnloader = textureUnloader;
		if (m_dataLoader == null)
		{
			m_dataLoader = delegate(string name)
			{
				TextAsset textAsset = (TextAsset)Resources.Load(name);
				return textAsset.bytes;
			};
		}
		if (m_textureLoader == null)
		{
			m_textureLoader = (string name) => (Texture2D)Resources.Load(name);
		}
		if (m_textureUnloader == null)
		{
			m_textureUnloader = delegate(Texture2D texture)
			{
				Resources.UnloadAsset(texture);
			};
		}
	}

	public Data LoadData(string name)
	{
		if (!m_dataCache.TryGetValue(name, out var value))
		{
			Data entity = new Data(m_dataLoader(name));
			value = new CacheItem<Data>(entity);
			m_dataCache[name] = value;
		}
		value.Ref();
		return value.Entity();
	}

	public void UnloadData(string name)
	{
		if (m_dataCache.TryGetValue(name, out var value) && value.Unref() <= 0)
		{
			m_dataCache.Remove(name);
		}
	}

	public Material LoadTexture(string name)
	{
		if (!m_textureCache.TryGetValue(name, out var value))
		{
			Shader shader = GetShader("BitmapFont");
			Material material = new Material(shader);
			material.mainTexture = m_textureLoader(name);
			if (material.mainTexture != null)
			{
				material.mainTexture.name = "BitmapFont/" + name;
				material.name = material.mainTexture.name;
			}
			material.color = new Color(1f, 1f, 1f, 1f);
			value = new CacheItem<Material>(material);
			m_textureCache[name] = value;
		}
		value.Ref();
		return value.Entity();
	}

	public void UnloadTexture(string name)
	{
		if (m_textureCache.TryGetValue(name, out var value) && value.Unref() <= 0)
		{
			Material material = value.Entity();
			if (material.mainTexture != null)
			{
				m_textureUnloader((Texture2D)material.mainTexture);
			}
			UnityEngine.Object.Destroy(material);
			m_textureCache.Remove(name);
		}
	}

	public Shader GetShader(string name)
	{
		if (!m_shaderCache.TryGetValue(name, out var value))
		{
			value = Shader.Find(name);
			m_shaderCache[name] = value;
		}
		return value;
	}

	public void UnloadAll()
	{
		m_dataCache.Clear();
		foreach (CacheItem<Material> value in m_textureCache.Values)
		{
			Material material = value.Entity();
			if (material.mainTexture != null)
			{
				m_textureUnloader((Texture2D)material.mainTexture);
			}
			UnityEngine.Object.Destroy(material);
		}
		m_textureCache.Clear();
		m_shaderCache.Clear();
	}
}
