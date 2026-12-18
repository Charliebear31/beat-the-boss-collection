using LWF.Format;

namespace LWF;

public class Bitmap : Object
{
	public Bitmap(LWF lwf, Movie parent, int objId)
		: base(lwf, parent, global::LWF.Format.Object.Type.BITMAP, objId)
	{
		m_dataMatrixId = lwf.data.bitmaps[objId].matrixId;
		m_renderer = lwf.rendererFactory.ConstructBitmap(lwf, objId, this);
	}
}
