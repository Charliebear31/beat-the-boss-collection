using UnityEngine;

namespace LWF.CombinedMeshRenderer;

public class CombinedMeshBuffer
{
	public int[] objects;

	public Vector3[] vertices;

	public Vector2[] uv;

	public int[] triangles;

	public Color32[] colors32;

	public int index;

	public bool clean;

	public bool changed;

	public void Alloc(int n)
	{
		objects = new int[n];
		vertices = new Vector3[n * 4];
		uv = new Vector2[n * 4];
		triangles = new int[n * 6];
		colors32 = new Color32[n * 4];
		index = 0;
		clean = true;
		changed = true;
	}
}
