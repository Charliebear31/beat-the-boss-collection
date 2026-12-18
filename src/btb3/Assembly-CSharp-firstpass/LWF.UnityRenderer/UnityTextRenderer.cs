using LWF.CombinedMeshRenderer;
using UnityEngine;

namespace LWF.UnityRenderer;

public class UnityTextRenderer : TextRenderer
{
	private TextContext m_context;

	private Matrix4x4 m_matrix;

	private Matrix4x4 m_renderMatrix;

	private UnityEngine.Color m_colorMult;

	private bool m_shouldBeOnTop;

	private float m_zOffset;

	public UnityTextRenderer(LWF lwf, int objectId)
		: base(lwf)
	{
		Factory factory = lwf.rendererFactory as Factory;
		m_context = new TextContext(factory, factory.gameObject, lwf.data, objectId);
		m_matrix = default(Matrix4x4);
		m_renderMatrix = default(Matrix4x4);
		m_colorMult = default(UnityEngine.Color);
		if (m_context != null && m_context.systemFontRenderer != null)
		{
			ISystemFontRenderer.Parameter systemFontRendererParameter = m_context.systemFontRendererParameter;
			float scaleByStage = lwf.scaleByStage;
			m_context.systemFontRenderer.Init(systemFontRendererParameter.mSize * scaleByStage, systemFontRendererParameter.mWidth * scaleByStage, systemFontRendererParameter.mHeight * scaleByStage, systemFontRendererParameter.mStyle, systemFontRendererParameter.mAlign, systemFontRendererParameter.mVerticalAlign, systemFontRendererParameter.mLineSpacing * scaleByStage, systemFontRendererParameter.mLetterSpacing * scaleByStage, systemFontRendererParameter.mLeftMargin * scaleByStage, systemFontRendererParameter.mRightMargin * scaleByStage);
		}
		if (lwf.rendererFactory is global::LWF.CombinedMeshRenderer.Factory factory2)
		{
			m_shouldBeOnTop = true;
			m_zOffset = Mathf.Abs(factory2.zRate);
		}
	}

	public override void Destruct()
	{
		if (m_context != null)
		{
			m_context.Destruct();
		}
		base.Destruct();
	}

	public override void SetText(string text)
	{
		if (m_context != null)
		{
			m_context.SetText(text);
		}
	}

	public override void Render(Matrix matrix, ColorTransform colorTransform, int renderingIndex, int renderingCount, bool visible)
	{
		if (m_context != null && visible)
		{
			float num = 1f;
			if (m_context.systemFontRenderer != null)
			{
				num /= m_lwf.scaleByStage;
			}
			Factory factory = m_context.factory;
			factory.ConvertMatrix(ref m_matrix, matrix, num, (!m_shouldBeOnTop) ? ((float)(renderingCount - renderingIndex)) : m_zOffset);
			Factory.MultiplyMatrix(ref m_renderMatrix, m_context.parent.transform.localToWorldMatrix, m_matrix);
			factory.ConvertColorTransform(ref m_colorMult, colorTransform);
			m_context.Render(m_renderMatrix, m_colorMult, m_context.parent.layer, factory.camera);
		}
	}
}
