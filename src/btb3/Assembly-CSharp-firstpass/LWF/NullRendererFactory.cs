namespace LWF;

public class NullRendererFactory : IRendererFactory
{
	public Renderer ConstructBitmap(LWF lwf, int objId, Bitmap bitmap)
	{
		return null;
	}

	public Renderer ConstructBitmapEx(LWF lwf, int objId, BitmapEx bitmapEx)
	{
		return null;
	}

	public TextRenderer ConstructText(LWF lwf, int objId, Text text)
	{
		return null;
	}

	public Renderer ConstructParticle(LWF lwf, int objId, Particle particle)
	{
		return null;
	}

	public void Init(LWF lwf)
	{
	}

	public void BeginRender(LWF lwf)
	{
	}

	public void EndRender(LWF lwf)
	{
	}

	public void Destruct()
	{
	}
}
