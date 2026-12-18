namespace LWF;

public class Renderer
{
	protected LWF m_lwf;

	public LWF lwf => m_lwf;

	public Renderer(LWF lwf)
	{
		m_lwf = lwf;
	}

	public virtual void Destruct()
	{
	}

	public virtual void Update(Matrix matrix, ColorTransform colorTransform)
	{
	}

	public virtual void Render(Matrix matrix, ColorTransform colorTransform, int renderingIndex, int renderingCount, bool visible)
	{
	}
}
