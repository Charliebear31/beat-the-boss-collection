using UnityEngine;

public class GeneralSpriteScript : MonoBehaviour
{
	public void ChangeSprite(string iSpriteName)
	{
		tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
		int spriteIdByName = component.GetSpriteIdByName(iSpriteName);
		if (spriteIdByName != 0)
		{
			component.spriteId = spriteIdByName;
		}
		else
		{
			Debug.LogError("The given sprite name doesn't exist in weapon collection");
		}
	}
}
