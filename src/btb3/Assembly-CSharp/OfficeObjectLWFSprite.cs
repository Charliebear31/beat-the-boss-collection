using System.Collections.Generic;
using UnityEngine;

public class OfficeObjectLWFSprite : StageObjectLWFSprite
{
	protected static List<string> availableTextures;

	protected static string[] texturePaths = new string[8] { "LWFSprites/Stage/Office/Worker1/", "LWFSprites/Stage/Office/Worker2/", "LWFSprites/Stage/Office/Worker3/", "LWFSprites/Stage/Office/Worker4/", "LWFSprites/Stage/Office/Worker5/", "LWFSprites/Stage/Office/Worker6/", "LWFSprites/Stage/Office/Worker7/", "LWFSprites/Stage/Office/Worker8/" };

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
