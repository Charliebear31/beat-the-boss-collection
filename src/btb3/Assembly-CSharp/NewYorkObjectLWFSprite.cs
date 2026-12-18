using System.Collections.Generic;
using UnityEngine;

public class NewYorkObjectLWFSprite : StageObjectLWFSprite
{
	protected static List<string> availableTextures;

	protected static string[] texturePaths = new string[7] { "LWFSprites/Stage/Tibet/Tibetan1/", "LWFSprites/Stage/Tibet/Tibetan2/", "LWFSprites/Stage/Tibet/Tibetan3/", "LWFSprites/Stage/Russia/Russian1/", "LWFSprites/Stage/Russia/Russian2/", "LWFSprites/Stage/Russia/Russian3/", "LWFSprites/Stage/Russia/Russian4/" };

	protected override void Awake()
	{
		animationTextureFolder = GetAvailableTexture();
		base.Awake();
	}

	protected static string GetAvailableTexture()
	{
		if (availableTextures == null)
		{
			availableTextures = new List<string>();
		}
		if (availableTextures.Count == 0)
		{
			Reset();
		}
		string text = availableTextures[Random.Range(0, availableTextures.Count)];
		availableTextures.Remove(text);
		return text;
	}

	protected static void Reset()
	{
		availableTextures.Clear();
		availableTextures.AddRange(texturePaths);
	}
}
