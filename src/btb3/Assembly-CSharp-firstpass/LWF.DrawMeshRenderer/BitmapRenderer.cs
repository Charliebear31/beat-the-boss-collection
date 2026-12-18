using LWF.UnityRenderer;
using UnityEngine;

namespace LWF.DrawMeshRenderer;

public class BitmapRenderer : Renderer
{
	private BitmapContext m_context;

	private MaterialPropertyBlock m_property;

	private Matrix4x4 m_matrix;

	private Matrix4x4 m_renderMatrix;

	private UnityEngine.Color m_colorMult;

	public BitmapRenderer(LWF lwf, BitmapContext context)
		: base(lwf)
	{
		m_context = context;
		m_property = new MaterialPropertyBlock();
		m_matrix = default(Matrix4x4);
		m_renderMatrix = default(Matrix4x4);
		m_colorMult = default(UnityEngine.Color);
	}

	public override void Render(Matrix matrix, ColorTransform colorTransform, int renderingIndex, int renderingCount, bool visible)
	{
		if (m_context == null || !visible)
		{
			return;
		}
		Factory factory = m_context.factory;
		factory.ConvertColorTransform(ref m_colorMult, colorTransform);
		if (!(m_colorMult.a <= 0f))
		{
			if (m_context.premultipliedAlpha)
			{
				m_colorMult.r *= m_colorMult.a;
				m_colorMult.g *= m_colorMult.a;
				m_colorMult.b *= m_colorMult.a;
			}
			factory.ConvertMatrix(ref m_matrix, matrix, 1f, renderingCount - renderingIndex, m_context.height);
			global::LWF.UnityRenderer.Factory.MultiplyMatrix(ref m_renderMatrix, factory.gameObject.transform.localToWorldMatrix, m_matrix);
			m_property.Clear();
			m_property.SetColor("_Color", m_colorMult);
			Graphics.DrawMesh(m_context.mesh, m_renderMatrix, m_context.material, factory.gameObject.layer, factory.camera, 0, m_property);
		}
	}
}
