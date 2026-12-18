using System;
using UnityEngine;

namespace LWF.UnityRenderer;

public class TextureContext
{
	public Material material;

	public Action<Texture2D> unloader;

	public TextureContext(Material m, Action<Texture2D> u)
	{
		material = m;
		unloader = u;
	}
}
