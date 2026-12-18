using System;
using LWF.Format;

namespace LWF;

public class Object
{
	protected LWF m_lwf;

	protected Movie m_parent;

	protected global::LWF.Format.Object.Type m_type;

	protected int m_execCount;

	protected int m_objectId;

	protected int m_matrixId;

	protected int m_colorTransformId;

	protected Matrix m_matrix;

	protected int m_dataMatrixId;

	protected ColorTransform m_colorTransform;

	protected Renderer m_renderer;

	protected bool m_matrixIdChanged;

	protected bool m_colorTransformIdChanged;

	protected bool m_updated;

	public LWF lwf => m_lwf;

	public Movie parent => m_parent;

	public global::LWF.Format.Object.Type type => m_type;

	public int objectId => m_objectId;

	public int matrixId => m_matrixId;

	public int colorTransformId => m_colorTransformId;

	public Matrix matrix => m_matrix;

	public ColorTransform colorTransform => m_colorTransform;

	public bool matrixIdChanged
	{
		get
		{
			return m_matrixIdChanged;
		}
		set
		{
			m_matrixIdChanged = value;
		}
	}

	public bool colorTransformIdChanged
	{
		get
		{
			return m_colorTransformIdChanged;
		}
		set
		{
			m_colorTransformIdChanged = value;
		}
	}

	public bool updated => m_updated;

	public int execCount
	{
		get
		{
			return m_execCount;
		}
		set
		{
			m_execCount = value;
		}
	}

	public Object()
	{
	}

	public Object(LWF lwf, Movie parent, int type, int objId)
		: this(lwf, parent, (global::LWF.Format.Object.Type)type, objId)
	{
	}

	public Object(LWF lwf, Movie parent, global::LWF.Format.Object.Type type, int objId)
	{
		m_lwf = lwf;
		m_parent = parent;
		m_type = type;
		m_objectId = objId;
		m_matrixId = -1;
		m_colorTransformId = -1;
		m_matrixIdChanged = true;
		m_colorTransformIdChanged = true;
		m_matrix = new Matrix(0f, 0f, 0f, 0f, 0f, 0f);
		m_colorTransform = new ColorTransform(0f, 0f, 0f, 0f);
		m_execCount = 0;
		m_updated = false;
	}

	public virtual void Exec(int matrixId = 0, int colorTransformId = 0)
	{
		if (m_matrixId != matrixId)
		{
			m_matrixIdChanged = true;
			m_matrixId = matrixId;
		}
		if (m_colorTransformId != colorTransformId)
		{
			m_colorTransformIdChanged = true;
			m_colorTransformId = colorTransformId;
		}
	}

	public virtual void Update(Matrix m, ColorTransform c)
	{
		m_updated = true;
		if (m != null)
		{
			Utility.CalcMatrix(m_lwf, m_matrix, m, m_dataMatrixId);
			m_matrixIdChanged = false;
		}
		if (c != null)
		{
			Utility.CopyColorTransform(m_colorTransform, c);
			m_colorTransformIdChanged = false;
		}
		m_lwf.RenderObject();
	}

	public virtual void Render(bool v, int rOffset)
	{
		if (m_renderer != null)
		{
			int renderingIndex = m_lwf.renderingIndex;
			int renderingIndexOffsetted = m_lwf.renderingIndexOffsetted;
			int renderingCount = m_lwf.renderingCount;
			if (rOffset != int.MinValue)
			{
				renderingIndex = renderingIndexOffsetted - rOffset + renderingCount;
			}
			m_renderer.Render(m_matrix, m_colorTransform, renderingIndex, renderingCount, v);
		}
		m_lwf.RenderObject();
	}

	public virtual void Inspect(Action<Object, int, int, int> inspector, int hierarchy, int depth, int rOffset)
	{
		int arg = m_lwf.renderingIndex;
		int renderingIndexOffsetted = m_lwf.renderingIndexOffsetted;
		int renderingCount = m_lwf.renderingCount;
		if (rOffset != int.MinValue)
		{
			arg = renderingIndexOffsetted + rOffset + renderingCount;
		}
		inspector(this, hierarchy, depth, arg);
		m_lwf.RenderObject();
	}

	public virtual void Destroy()
	{
		if (m_renderer != null)
		{
			m_renderer.Destruct();
			m_renderer = null;
		}
	}

	public bool IsButton()
	{
		return m_type == global::LWF.Format.Object.Type.BUTTON;
	}

	public bool IsMovie()
	{
		return (m_type == global::LWF.Format.Object.Type.MOVIE || m_type == global::LWF.Format.Object.Type.ATTACHEDMOVIE) ? true : false;
	}

	public bool IsParticle()
	{
		return m_type == global::LWF.Format.Object.Type.PARTICLE;
	}

	public bool IsProgramObject()
	{
		return m_type == global::LWF.Format.Object.Type.PROGRAMOBJECT;
	}

	public bool IsText()
	{
		return m_type == global::LWF.Format.Object.Type.TEXT;
	}
}
