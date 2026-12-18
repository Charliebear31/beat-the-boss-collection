using UnityEngine;

public class FoodRemainsScript : MonoBehaviour
{
	public virtual void changeSprite(string spriteType)
	{
		tk2dSprite component = GetComponent<tk2dSprite>();
		int spriteIdByName = component.GetSpriteIdByName(spriteType);
		component.spriteId = spriteIdByName;
	}
}
