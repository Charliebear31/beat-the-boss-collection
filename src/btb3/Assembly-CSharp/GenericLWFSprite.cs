using UnityEngine;

public class GenericLWFSprite : LWFSprite
{
	public bool overrideDefaultScale;

	public Vector3 spriteScale = GHConst.LWF_SPRITE_SCALE;

	protected virtual void Start()
	{
		if (overrideDefaultScale)
		{
			base.gameObject.transform.localScale = spriteScale;
		}
		else
		{
			base.gameObject.transform.localScale = GHConst.LWF_SPRITE_SCALE;
		}
		if (loadOnStart)
		{
			Initialize();
		}
	}
}
