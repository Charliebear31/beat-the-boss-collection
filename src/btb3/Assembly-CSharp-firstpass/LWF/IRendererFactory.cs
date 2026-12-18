namespace LWF;

public interface IRendererFactory
{
	Renderer ConstructBitmap(LWF lwf, int objId, Bitmap bitmap);

	Renderer ConstructBitmapEx(LWF lwf, int objId, BitmapEx bitmapEx);

	TextRenderer ConstructText(LWF lwf, int objId, Text text);

	Renderer ConstructParticle(LWF lwf, int objId, Particle particle);

	void Init(LWF lwf);

	void BeginRender(LWF lwf);

	void EndRender(LWF lwf);

	void Destruct();
}
