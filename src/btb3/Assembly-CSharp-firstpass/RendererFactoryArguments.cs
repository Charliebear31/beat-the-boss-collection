using System;
using LWF;
using UnityEngine;

public class RendererFactoryArguments
{
	public Data data;

	public GameObject gameObject;

	public float zOffset;

	public float zRate;

	public int renderQueueOffset;

	public Camera camera;

	public string texturePrefix;

	public string fontPrefix;

	public Func<string, Texture2D> textureLoader;

	public Action<Texture2D> textureUnloader;

	public RendererFactoryArguments(Data d, GameObject gObj, float zOff, float zR, int rQOff, Camera cam, string texturePrfx, string fontPrfx, Func<string, Texture2D> textureLdr, Action<Texture2D> textureUnldr)
	{
		data = d;
		gameObject = gObj;
		zOffset = zOff;
		zRate = zR;
		renderQueueOffset = rQOff;
		camera = cam;
		texturePrefix = texturePrfx;
		fontPrefix = fontPrfx;
		textureLoader = textureLdr;
		textureUnloader = textureUnldr;
	}
}
