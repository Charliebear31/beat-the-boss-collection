using System.Collections.Generic;
using UnityEngine;

public class tk2dIndex : ScriptableObject
{
	public int version;

	public static int CURRENT_VERSION = 2;

	[SerializeField]
	private List<tk2dGenericIndexItem> spriteAnimationIndex = new List<tk2dGenericIndexItem>();

	[SerializeField]
	private List<tk2dGenericIndexItem> fontIndex = new List<tk2dGenericIndexItem>();

	[SerializeField]
	private List<tk2dSpriteCollectionIndex> spriteCollectionIndex = new List<tk2dSpriteCollectionIndex>();

	public tk2dSpriteCollectionIndex[] GetSpriteCollectionIndex()
	{
		spriteCollectionIndex.RemoveAll((tk2dSpriteCollectionIndex item) => item == null);
		return spriteCollectionIndex.ToArray();
	}

	public void AddSpriteCollectionData(tk2dSpriteCollectionData sc)
	{
	}

	private void PruneGenericList(ref List<tk2dGenericIndexItem> list)
	{
	}

	public tk2dGenericIndexItem[] GetSpriteAnimations()
	{
		PruneGenericList(ref spriteAnimationIndex);
		return spriteAnimationIndex.ToArray();
	}

	public void AddSpriteAnimation(tk2dSpriteAnimation anim)
	{
	}

	public tk2dGenericIndexItem[] GetFonts()
	{
		PruneGenericList(ref fontIndex);
		return fontIndex.ToArray();
	}

	public void AddOrUpdateFont(tk2dFont font)
	{
	}
}
