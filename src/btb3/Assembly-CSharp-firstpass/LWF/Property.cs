using System;

namespace LWF;

public class Property
{
	public LWF m_lwf;

	public Matrix m_matrix;

	public ColorTransform m_colorTransform;

	public float m_scaleX = 1f;

	public float m_scaleY = 1f;

	public float m_rotation;

	public int m_renderingOffset;

	public bool m_hasMatrix;

	public bool m_hasColorTransform;

	public Matrix matrix => m_matrix;

	public ColorTransform colorTransform => m_colorTransform;

	public int renderingOffset => m_renderingOffset;

	public bool hasMatrix => m_hasMatrix;

	public bool hasColorTransform => m_hasColorTransform;

	public bool hasRenderingOffset => m_renderingOffset != int.MinValue;

	public Property(LWF lwf)
	{
		m_lwf = lwf;
		m_matrix = new Matrix();
		m_colorTransform = new ColorTransform();
		ClearRenderingOffset();
	}

	public void Clear()
	{
		m_scaleX = 1f;
		m_scaleY = 1f;
		m_rotation = 0f;
		m_matrix.Clear();
		m_colorTransform.Clear();
		if (m_hasMatrix || m_hasColorTransform)
		{
			m_lwf.SetPropertyDirty();
			m_hasMatrix = false;
			m_hasColorTransform = false;
		}
		ClearRenderingOffset();
	}

	public void Move(float x, float y)
	{
		m_matrix.translateX += x;
		m_matrix.translateY += y;
		m_hasMatrix = true;
		m_lwf.SetPropertyDirty();
	}

	public void MoveTo(float x, float y)
	{
		m_matrix.translateX = x;
		m_matrix.translateY = y;
		m_hasMatrix = true;
		m_lwf.SetPropertyDirty();
	}

	public void Rotate(float degree)
	{
		RotateTo(m_rotation + degree);
	}

	public void RotateTo(float degree)
	{
		m_rotation = degree;
		SetScaleAndRotation();
	}

	public void Scale(float x, float y)
	{
		m_scaleX *= x;
		m_scaleY *= y;
		SetScaleAndRotation();
	}

	public void ScaleTo(float x, float y)
	{
		m_scaleX = x;
		m_scaleY = y;
		SetScaleAndRotation();
	}

	private void SetScaleAndRotation()
	{
		float num = m_rotation * (float)Math.PI / 180f;
		float num2 = (float)Math.Cos(num);
		float num3 = (float)Math.Sin(num);
		m_matrix.scaleX = m_scaleX * num2;
		m_matrix.skew0 = m_scaleY * (0f - num3);
		m_matrix.skew1 = m_scaleX * num3;
		m_matrix.scaleY = m_scaleY * num2;
		m_hasMatrix = true;
		m_lwf.SetPropertyDirty();
	}

	public void SetMatrix(Matrix m, float sX = 1f, float sY = 1f, float r = 0f)
	{
		m_matrix.Set(m);
		m_scaleX = sX;
		m_scaleY = sY;
		m_rotation = r;
		m_hasMatrix = true;
		m_lwf.SetPropertyDirty();
	}

	public void SetAlpha(float alpha)
	{
		m_colorTransform.multi.alpha = alpha;
		m_hasColorTransform = true;
		m_lwf.SetPropertyDirty();
	}

	public void SetRed(float red)
	{
		m_colorTransform.multi.red = red;
		m_hasColorTransform = true;
		m_lwf.SetPropertyDirty();
	}

	public void SetGreen(float green)
	{
		m_colorTransform.multi.green = green;
		m_hasColorTransform = true;
		m_lwf.SetPropertyDirty();
	}

	public void SetBlue(float blue)
	{
		m_colorTransform.multi.blue = blue;
		m_hasColorTransform = true;
		m_lwf.SetPropertyDirty();
	}

	public void SetColorTransform(ColorTransform c)
	{
		m_colorTransform.Set(c);
		m_hasColorTransform = true;
		m_lwf.SetPropertyDirty();
	}

	public void SetRenderingOffset(int rOffset)
	{
		m_renderingOffset = rOffset;
	}

	public void ClearRenderingOffset()
	{
		m_renderingOffset = int.MinValue;
	}
}
