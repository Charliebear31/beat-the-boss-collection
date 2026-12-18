using LWF.Format;

namespace LWF;

public class Particle : Object
{
	public Particle(LWF lwf, Movie parent, int objId)
		: base(lwf, parent, global::LWF.Format.Object.Type.PARTICLE, objId)
	{
		m_dataMatrixId = lwf.data.particles[objId].matrixId;
		m_renderer = lwf.rendererFactory.ConstructParticle(lwf, objId, this);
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
