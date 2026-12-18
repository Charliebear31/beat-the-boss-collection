using UnityEngine;

public class ExchangelableFoodWeaponScript : FoodWeaponScript
{
	public string[] spriteNames;

	public int basicSpriteNum;

	protected tk2dSprite mySprite;

	public float[] spriteColliderRadius;

	public float[] spriteColliderHeight;

	public int[] spriteColliderDirection;

	public string[] remainsColour;

	public GameObject[] DestroyPSArray;

	protected int chosenSpriteNum;

	protected override void Start()
	{
		base.Start();
		chosenSpriteNum = 0;
		int num = spriteNames.Length - 1;
		if (num > 0)
		{
			if (base.weaponLevelInInt == 0 && basicSpriteNum > 0 && basicSpriteNum <= num)
			{
				chosenSpriteNum = Random.Range(0, basicSpriteNum);
			}
			else
			{
				chosenSpriteNum = Random.Range(0, spriteNames.Length);
			}
			CapsuleCollider component = base.gameObject.GetComponent<CapsuleCollider>();
			if (spriteColliderRadius.Length == num + 1)
			{
				component.radius = spriteColliderRadius[chosenSpriteNum];
			}
			if (spriteColliderHeight.Length == num + 1)
			{
				component.height = spriteColliderHeight[chosenSpriteNum];
			}
			if (spriteColliderDirection.Length == num + 1)
			{
				component.direction = spriteColliderDirection[chosenSpriteNum];
			}
			mySprite = GetComponent<tk2dSprite>();
			int spriteIdByName = mySprite.GetSpriteIdByName(spriteNames[chosenSpriteNum]);
			mySprite.spriteId = spriteIdByName;
			if (DestroyPSArray[chosenSpriteNum] != null && DestroyPSArray.Length == num + 1)
			{
				destroyPSPrefab = DestroyPSArray[chosenSpriteNum];
			}
			FoodRemainsScript component2 = prefabRemainsOnHead[0].GetComponent<FoodRemainsScript>();
			if (component2 != null && remainsColour[chosenSpriteNum] != null)
			{
				component2.changeSprite(remainsColour[chosenSpriteNum]);
			}
			component2 = prefabRemainsOnBody[0].GetComponent<FoodRemainsScript>();
			if (component2 != null && remainsColour[chosenSpriteNum] != null)
			{
				component2.changeSprite(remainsColour[chosenSpriteNum]);
			}
		}
	}
}
