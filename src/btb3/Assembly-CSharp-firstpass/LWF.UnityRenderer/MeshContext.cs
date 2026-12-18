using UnityEngine;

namespace LWF.UnityRenderer;

public class MeshContext
{
	public Mesh mesh;

	public float height;

	public MeshContext(Mesh m, float h)
	{
		mesh = m;
		height = h;
	}
}
