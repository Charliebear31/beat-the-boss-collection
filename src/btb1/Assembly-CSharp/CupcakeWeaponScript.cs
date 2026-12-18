using UnityEngine;

public class CupcakeWeaponScript : DessertWeaponScript
{
	public Color[] cupcakeColours;

	private int firstColour = -1;

	private int secondColour = -1;

	protected override void Start()
	{
		if (cupcakeColours != null && cupcakeColours.Length > 1)
		{
			firstColour = Random.Range(0, cupcakeColours.Length);
			for (secondColour = firstColour; secondColour == firstColour; secondColour = Random.Range(0, cupcakeColours.Length))
			{
			}
			tk2dSprite[] componentsInChildren = GetComponentsInChildren<tk2dSprite>();
			tk2dSprite[] array = componentsInChildren;
			foreach (tk2dSprite tk2dSprite2 in array)
			{
				if (tk2dSprite2.gameObject.name == "cupcakeCupAndStars")
				{
					tk2dSprite2.color = cupcakeColours[firstColour];
				}
				else if (tk2dSprite2.gameObject.name == "cupcakeIcing")
				{
					tk2dSprite2.color = cupcakeColours[secondColour];
				}
			}
		}
		base.Start();
	}

	protected override void ShowFruitRemains(GameObject[] iFruitRemains, Vector3 iPos, GameObject iObjectToAttach, float randomScale, float randomPos)
	{
		if (iObjectToAttach.name == "head" && remainsOnHeadSpecialPrefab != null && Random.value < chanceSPecialByLevel[currentLevel])
		{
			if (iFruitRemains != null && iFruitRemains.Length != 0)
			{
				Vector3 iPosition = new Vector3(Random.Range(iPos.x - randomPos, iPos.x + randomPos), Random.Range(iPos.y - randomPos, iPos.y + randomPos), -1.002f);
				int num = (int)((float)iFruitRemains.Length * Random.value);
				GameController.instance.CreateFruitRemains(iFruitRemains[num], iObjectToAttach.transform, iPosition, 1f, cupcakeColours[secondColour]);
				iPosition.z -= 0.3f;
				GameController.instance.CreateFruitRemains(remainsOnHeadSpecialPrefab, iObjectToAttach.transform, iPosition, 1f, cupcakeColours[firstColour]);
			}
		}
		else if (iFruitRemains != null && iFruitRemains.Length != 0)
		{
			Vector3 iPosition2 = new Vector3(Random.Range(iPos.x - randomPos, iPos.x + randomPos), Random.Range(iPos.y - randomPos, iPos.y + randomPos), -1.002f);
			int num2 = (int)((float)iFruitRemains.Length * Random.value);
			GameController.instance.CreateFruitRemains(iFruitRemains[num2], iObjectToAttach.transform, iPosition2, randomScale, cupcakeColours[secondColour]);
		}
	}
}
