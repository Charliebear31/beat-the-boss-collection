using UnityEngine;

namespace LWF.CombinedMeshRenderer;

public class BitmapRenderer : Renderer
{
	private BitmapContext m_context;

	private Matrix4x4 m_matrix;

	private UnityEngine.Color m_colorMult;

	private bool m_available;

	private static Color32 s_clearColor = new Color32(0, 0, 0, 0);

	public BitmapRenderer(LWF lwf, BitmapContext context)
		: base(lwf)
	{
		m_context = context;
		m_matrix = default(Matrix4x4);
		m_colorMult = default(UnityEngine.Color);
		m_available = false;
		if (m_context != null)
		{
			m_context.factory.AddBitmap();
		}
	}

	public override void Destruct()
	{
		if (m_context != null)
		{
			m_context.factory.DeleteBitmap();
		}
		base.Destruct();
	}

	public override void Render(Matrix matrix, ColorTransform colorTransform, int renderingIndex, int renderingCount, bool visible)
	{
		if (m_context == null)
		{
			return;
		}
		Factory factory = m_context.factory;
		CombinedMeshBuffer buffer = factory.buffer;
		int num = buffer.index++;
		if (!factory.updated)
		{
			return;
		}
		int num2;
		if (visible)
		{
			factory.ConvertColorTransform(ref m_colorMult, colorTransform);
			if (!(m_colorMult.a <= 0f))
			{
				if (factory.premultipliedAlpha)
				{
					m_colorMult.r *= m_colorMult.a;
					m_colorMult.g *= m_colorMult.a;
					m_colorMult.b *= m_colorMult.a;
				}
				Color32 color = m_colorMult;
				factory.ConvertMatrix(ref m_matrix, matrix, 1f, renderingCount - renderingIndex, m_context.height);
				num2 = num * 4;
				Color32 color2 = buffer.colors32[num2];
				if (color2.r != color.r || color2.g != color.g || color2.b != color.b || color2.a != color.a)
				{
					for (int i = 0; i < 4; i++)
					{
						buffer.colors32[num2 + i] = color;
					}
				}
				if (!buffer.clean && m_available && buffer.objects[num] == m_context.objectId)
				{
					num2 = num * 4;
					for (int j = 0; j < 4; j++)
					{
						ref Vector3 reference = ref buffer.vertices[num2 + j];
						reference = m_matrix.MultiplyPoint3x4(m_context.vertices[j]);
					}
					return;
				}
				buffer.objects[num] = m_context.objectId;
				num2 = num * 4;
				for (int k = 0; k < 4; k++)
				{
					ref Vector3 reference2 = ref buffer.vertices[num2 + k];
					reference2 = m_matrix.MultiplyPoint3x4(m_context.vertices[k]);
					ref Vector2 reference3 = ref buffer.uv[num2 + k];
					reference3 = m_context.uv[k];
				}
				int num3 = num * 4;
				num2 = num * 6;
				for (int l = 0; l < 6; l++)
				{
					buffer.triangles[num2 + l] = m_context.triangles[l] + num3;
				}
				buffer.changed = true;
				m_available = true;
				return;
			}
		}
		factory.ConvertMatrix(ref m_matrix, matrix, 1f, renderingCount - renderingIndex, m_context.height);
		Vector3 vector = m_matrix.MultiplyPoint3x4(m_context.vertices[0]);
		num2 = num * 4;
		for (int m = 0; m < 4; m++)
		{
			buffer.vertices[num2 + m] = vector;
			ref Color32 reference4 = ref buffer.colors32[num2 + m];
			reference4 = s_clearColor;
		}
		m_available = false;
	}
}
