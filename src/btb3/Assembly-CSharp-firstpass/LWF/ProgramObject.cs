using System;
using LWF.Format;

namespace LWF;

public class ProgramObject : Object
{
	public ProgramObject(LWF lwf, Movie parent, int objId)
		: base(lwf, parent, global::LWF.Format.Object.Type.PROGRAMOBJECT, objId)
	{
		global::LWF.Format.ProgramObject programObject = lwf.data.programObjects[objId];
		m_dataMatrixId = programObject.matrixId;
		Func<ProgramObject, int, int, int, Renderer> programObjectConstructor = lwf.GetProgramObjectConstructor(objId);
		if (programObjectConstructor != null)
		{
			m_renderer = programObjectConstructor(this, objId, programObject.width, programObject.height);
		}
	}

	public override void Update(Matrix m, ColorTransform c)
	{
		base.Update(m, c);
		if (m_renderer != null)
		{
			m_renderer.Update(m_matrix, m_colorTransform);
		}
	}
}
