using UnityEngine;

public class DessertWeaponScript : FruitWeaponScript
{
	public GameObject remainsOnHeadSpecialPrefab;

	public bool specialHasRandomPosition;

	public float[] chanceSPecialByLevel = new float[3] { 0.01f, 0.01f, 0.01f };

	protected override void ShowFruitRemains(GameObject[] iFruitRemains, Vector3 iPos, GameObject iObjectToAttach, float randomScale, float randomPos)
	{
		if (iObjectToAttach.name == "head")
		{
			if (remainsOnHeadSpecialPrefab != null && Random.value < chanceSPecialByLevel[currentLevel])
			{
				Vector3 iPosition = new Vector3(iObjectToAttach.transform.position.x, iObjectToAttach.transform.position.y, -1.002f);
				GameController.instance.CreateFruitRemains(remainsOnHeadSpecialPrefab, iObjectToAttach.transform, iPosition, 1f);
			}
			else
			{
				base.ShowFruitRemains(iFruitRemains, iPos, iObjectToAttach, randomScale, randomPos);
			}
		}
		else
		{
			base.ShowFruitRemains(iFruitRemains, iPos, iObjectToAttach, randomScale, randomPos);
		}
	}
}
