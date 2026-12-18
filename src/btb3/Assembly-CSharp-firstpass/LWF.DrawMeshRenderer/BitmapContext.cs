using LWF.Format;
using LWF.UnityRenderer;
using UnityEngine;

namespace LWF.DrawMeshRenderer;

public class BitmapContext
{
	private Factory m_factory;

	private Material m_material;

	private Mesh m_mesh;

	private Data m_data;

	private float m_height;

	private string m_textureName;

	private int m_bitmapExId;

	private bool m_premultipliedAlpha;

	public Factory factory => m_factory;

	public Material material => m_material;

	public Mesh mesh => m_mesh;

	public float height => m_height;

	public int bitmapExId => m_bitmapExId;

	public bool premultipliedAlpha => m_premultipliedAlpha;

	public BitmapContext(Factory factory, Data data, global::LWF.Format.BitmapEx bitmapEx, int bitmapExId)
	{
		m_factory = factory;
		m_data = data;
		m_bitmapExId = bitmapExId;
		TextureFragment textureFragment = data.textureFragments[bitmapEx.textureFragmentId];
		global::LWF.Format.Texture texture = data.textures[textureFragment.textureId];
		m_textureName = factory.texturePrefix + texture.filename;
		m_premultipliedAlpha = texture.format == 1;
		m_material = ResourceCache.SharedInstance().LoadTexture(data.name, m_textureName, texture.format, factory.textureLoader, factory.textureUnloader);
		if (factory.renderQueueOffset != 0)
		{
			m_material.renderQueue += factory.renderQueueOffset;
		}
		MeshContext meshContext = ResourceCache.SharedInstance().LoadMesh(data.name, data, bitmapEx, bitmapExId);
		m_mesh = meshContext.mesh;
		m_height = meshContext.height;
	}

	public void Destruct()
	{
		ResourceCache.SharedInstance().UnloadMesh(m_data.name, m_bitmapExId);
		ResourceCache.SharedInstance().UnloadTexture(m_data.name, m_textureName);
	}
}
