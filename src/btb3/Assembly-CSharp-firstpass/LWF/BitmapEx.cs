using LWF.Format;

namespace LWF;

public class BitmapEx : Object
{
	public BitmapEx(LWF lwf, Movie parent, int objId)
		: base(lwf, parent, global::LWF.Format.Object.Type.BITMAPEX, objId)
	{
		m_dataMatrixId = lwf.data.bitmapExs[objId].matrixId;
		m_renderer = lwf.rendererFactory.ConstructBitmapEx(lwf, objId, this);
	}
}
