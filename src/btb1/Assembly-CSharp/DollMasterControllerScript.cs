using System.Collections;
using UnityEngine;

public class DollMasterControllerScript : MonoBehaviour
{
	public ArrayList dollPieces = new ArrayList();

	private GameObject lastDoll;

	public int dollpieces;

	private int recoveredPieces;

	public GameObject[] dollWeapons;

	public GameObject DollActivatePS;

	public void AddDollPiece(GameObject iDollPiece)
	{
		dollPieces.Add(iDollPiece);
		dollpieces++;
	}

	public void ActivateDolls()
	{
		GameObject gameObject = dollPieces[dollpieces - 1] as GameObject;
		DollPuppetControllerScript component = gameObject.GetComponent<DollPuppetControllerScript>();
		component.isAliveFlag = true;
		GameObject gameObject2;
		DollPuppetControllerScript component2;
		if (dollpieces != 1)
		{
			gameObject2 = dollPieces[dollpieces - 2] as GameObject;
			component2 = gameObject2.GetComponent<DollPuppetControllerScript>();
			component2.isAliveFlag = true;
		}
		else
		{
			gameObject2 = base.gameObject;
			component2 = gameObject2.GetComponent<DollPuppetControllerScript>();
			component2.isAliveFlag = true;
		}
		if (lastDoll == null)
		{
			component.jumpTarget = gameObject2;
			component2.jumpTarget = gameObject;
		}
		else
		{
			component.jumpTarget = lastDoll;
			component2.jumpTarget = lastDoll;
		}
		dollpieces -= 2;
	}

	public void AddLastPiece(GameObject DollPiece)
	{
		lastDoll = DollPiece.gameObject;
	}

	public void updateRegroup(GameObject iDollPiece)
	{
		recoveredPieces++;
		MonoBehaviour.print("recovered: " + recoveredPieces);
		if (recoveredPieces == 2)
		{
			int num = 4;
			GameObject gameObject = lastDoll.gameObject;
			lastDoll = null;
			Object.Destroy(gameObject.gameObject);
			GameObject original = dollWeapons[num - 1];
			lastDoll = Object.Instantiate(original, iDollPiece.transform.position, Quaternion.identity) as GameObject;
			ActivateDolls();
		}
		else if (recoveredPieces == 4 || recoveredPieces == 6 || recoveredPieces == 8)
		{
			int num2 = 5 - recoveredPieces / 2;
			GameObject gameObject2 = lastDoll.gameObject;
			lastDoll = null;
			Object.Destroy(gameObject2.gameObject);
			GameObject original2 = dollWeapons[num2 - 1];
			lastDoll = Object.Instantiate(original2, iDollPiece.transform.position, Quaternion.identity) as GameObject;
			if (num2 != 1)
			{
				lastDoll.GetComponent<DollPrefabCreateScript>().DollMaster = base.gameObject;
				ActivateDolls();
			}
			else
			{
				Object.Destroy(base.gameObject);
			}
		}
	}
}
