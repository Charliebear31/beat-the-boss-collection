using System;
using UnityEngine;

public class ChocolateWeaponScript : FoodWeaponScript
{
	public float chanceToExplodeRemainsOnScreen = 0.3f;

	protected int remainsID;

	protected override void Start()
	{
		base.Start();
		base.transform.parent = PlayScene.instance.GetCurrentStage().transform;
		int num = UnityEngine.Random.Range(1, 8);
		remainsID = base.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("ChocolateRemains01");
		base.gameObject.GetComponent<tk2dSprite>().spriteId = base.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("Chocolate0" + num);
		switch (num)
		{
		case 1:
			remainsID = base.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("ChocolateRemains01");
			break;
		case 2:
			remainsID = base.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("ChocolateRemains04");
			break;
		case 3:
			remainsID = base.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("ChocolateRemains03");
			break;
		case 4:
			remainsID = base.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("ChocolateRemains02");
			break;
		case 5:
			remainsID = base.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("ChocolateRemains02");
			break;
		case 6:
			remainsID = base.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("ChocolateRemains02");
			break;
		case 7:
			remainsID = base.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("ChocolateRemains03");
			break;
		}
		DetonatableObjectScript component = base.gameObject.GetComponent<DetonatableObjectScript>();
		component.detonateCall = (DetonatableObjectScript.DetonateCall)Delegate.Combine(component.detonateCall, new DetonatableObjectScript.DetonateCall(DetonationExplosion));
	}

	protected override void ShowFruitRemains(GameObject[] iRemains, Vector3 iPos, GameObject iObjectToAttach, float remainScale, float randomPos)
	{
		if (iRemains != null && iRemains.Length != 0)
		{
			Vector3 position = new Vector3(UnityEngine.Random.Range(iPos.x - randomPos, iPos.x + randomPos), UnityEngine.Random.Range(iPos.y - randomPos, iPos.y + randomPos), -1.006f);
			int num = (int)((float)iRemains.Length * UnityEngine.Random.value);
			GameObject gameObject = UnityEngine.Object.Instantiate(iRemains[num], position, Quaternion.identity) as GameObject;
			float angle = UnityEngine.Random.value * 360f;
			gameObject.transform.localScale = remainScale * Vector3.one;
			gameObject.transform.Rotate(Vector3.forward, angle);
			gameObject.transform.parent = iObjectToAttach.transform;
			gameObject.GetComponent<tk2dSprite>().spriteId = remainsID;
		}
	}

	protected void DetonationExplosion()
	{
		Collider[] array = Physics.OverlapSphere(base.transform.position, explosionRadius);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if (!collider)
			{
				continue;
			}
			float remainScale = 1f;
			float randomPos = 0.1f;
			BodyPart component = collider.gameObject.GetComponent<BodyPart>();
			if (component != null)
			{
				if (component.bodyPartType == BodyPartType.Head)
				{
					ShowFruitRemains(prefabRemainsOnHead, component.gameObject.transform.position, component.gameObject, remainScale, randomPos);
					continue;
				}
				remainScale = 0.7f;
				randomPos = 0.05f;
				ShowFruitRemains(prefabRemainsOnBody, component.gameObject.transform.position, component.gameObject, remainScale, randomPos);
			}
		}
		if (UnityEngine.Random.value <= chanceToExplodeRemainsOnScreen)
		{
			GameObject gameObject = prefabRemainsOnOther[UnityEngine.Random.Range(0, prefabRemainsOnOther.Length)];
			if (gameObject != null)
			{
				gameObject.GetComponent<tk2dSprite>().spriteId = remainsID;
				PlayScene.instance.mainCameraScript.AddRemainsToCamera(gameObject, base.transform.position, 0.4f, Quaternion.identity, 360f, Vector3.one * 2f, 0.3f);
			}
		}
		UnityEngine.Object.Destroy(base.gameObject);
	}
}
