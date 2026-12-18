using UnityEngine;

public class DessertWeaponScript : FoodWeaponScript
{
	public GameObject[] customizableRemains;

	protected WeaponCustomizationSprite[] remainsCustomiaztionSprites;

	protected override void OnCollisionEnter(Collision collision)
	{
		if (collision.gameObject.GetComponent<GunWeaponScript>() != null)
		{
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia19, 1);
			GameObject[] array = prefabRemainsOnHead;
			if (isCustomizable && currentSkin != 0 && customizableRemains != null)
			{
				array = customizableRemains;
			}
			if (array != null && array.Length != 0)
			{
				float num = 0.1f;
				Vector3 position = base.transform.position;
				Vector3 position2 = new Vector3(Random.Range(position.x - num, position.x + num), Random.Range(position.y - num, position.y + num), -55f);
				int num2 = (int)((float)array.Length * Random.value);
				GameObject gameObject = Object.Instantiate(array[num2], position2, Quaternion.identity);
				float angle = Random.value * 360f;
				gameObject.transform.Rotate(Vector3.forward, angle);
				gameObject.transform.localScale *= Random.Range(1.7f, 2.6f);
				PlayScene.instance.mainCameraScript.AddRemainsToCamera(gameObject);
				InitializeRemainsCustomization(currentSkin, gameObject);
			}
		}
		base.OnCollisionEnter(collision);
	}

	protected override void Start()
	{
		if (!isCustomizable || currentSkin != 0)
		{
		}
		base.Start();
	}

	protected override void ShowFruitRemains(GameObject[] iRemains, Vector3 iPos, GameObject iObjectToAttach, float randomScale, float randomPos)
	{
		if (isCustomizable && currentSkin != 0 && customizableRemains != null)
		{
			iRemains = customizableRemains;
		}
		if (iRemains != null && iRemains.Length != 0)
		{
			Vector3 position = new Vector3(Random.Range(iPos.x - randomPos, iPos.x + randomPos), Random.Range(iPos.y - randomPos, iPos.y + randomPos), -0.51026f);
			int num = (int)((float)iRemains.Length * Random.value);
			GameObject gameObject = Object.Instantiate(iRemains[num], position, Quaternion.identity);
			float angle = Random.value * 360f;
			gameObject.transform.Rotate(Vector3.forward, angle);
			gameObject.transform.parent = iObjectToAttach.transform;
			InitializeRemainsCustomization(currentSkin, gameObject);
		}
	}

	public virtual void InitializeRemainsCustomization(SkinID skinID, GameObject remains)
	{
		WeaponCustomizationSprite component = remains.GetComponent<WeaponCustomizationSprite>();
		WeaponCustomizationSprite[] componentsInChildren = remains.GetComponentsInChildren<WeaponCustomizationSprite>();
		if (component == null && componentsInChildren != null && componentsInChildren.Length > 0)
		{
			remainsCustomiaztionSprites = componentsInChildren;
		}
		else if (component != null && (componentsInChildren == null || componentsInChildren.Length <= 0))
		{
			remainsCustomiaztionSprites = new WeaponCustomizationSprite[1];
			remainsCustomiaztionSprites[0] = component;
		}
		else
		{
			if (!(component != null) || componentsInChildren == null || componentsInChildren.Length <= 0)
			{
				return;
			}
			remainsCustomiaztionSprites = new WeaponCustomizationSprite[componentsInChildren.Length + 1];
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				remainsCustomiaztionSprites[i] = componentsInChildren[i];
			}
			remainsCustomiaztionSprites[remainsCustomiaztionSprites.Length - 1] = component;
		}
		currentSkin = skinID;
		WeaponCustomizationSprite[] array = remainsCustomiaztionSprites;
		foreach (WeaponCustomizationSprite weaponCustomizationSprite in array)
		{
			weaponCustomizationSprite.SetSkin(currentSkin);
		}
	}
}
