using LWF.Format;

namespace LWF;

public class Graphic : Object
{
	private Object[] m_displayList;

	public Graphic(LWF lwf, Movie parent, int objId)
		: base(lwf, parent, global::LWF.Format.Object.Type.GRAPHIC, objId)
	{
		global::LWF.Format.Graphic graphic = lwf.data.graphics[objId];
		int graphicObjects = graphic.graphicObjects;
		m_displayList = new Object[graphicObjects];
		GraphicObject[] graphicObjects2 = lwf.data.graphicObjects;
		for (int i = 0; i < graphicObjects; i++)
		{
			GraphicObject graphicObject = graphicObjects2[graphic.graphicObjectId + i];
			Object @object = null;
			int graphicObjectId = graphicObject.graphicObjectId;
			if (graphicObjectId != -1)
			{
				switch ((GraphicObject.Type)graphicObject.graphicObjectType)
				{
				case GraphicObject.Type.BITMAP:
					@object = new Bitmap(lwf, parent, graphicObjectId);
					break;
				case GraphicObject.Type.BITMAPEX:
					@object = new BitmapEx(lwf, parent, graphicObjectId);
					break;
				case GraphicObject.Type.TEXT:
					@object = new Text(lwf, parent, graphicObjectId);
					break;
				}
				@object.Exec();
				m_displayList[i] = @object;
			}
		}
	}

	public override void Update(Matrix m, ColorTransform c)
	{
		int num = m_displayList.Length;
		for (int i = 0; i < num; i++)
		{
			m_displayList[i].Update(m, c);
		}
	}

	public override void Render(bool v, int rOffset)
	{
		if (v)
		{
			int num = m_displayList.Length;
			for (int i = 0; i < num; i++)
			{
				m_displayList[i].Render(v, rOffset);
			}
		}
	}

	public override void Destroy()
	{
		int num = m_displayList.Length;
		for (int i = 0; i < num; i++)
		{
			m_displayList[i].Destroy();
		}
		m_displayList = null;
	}
}
