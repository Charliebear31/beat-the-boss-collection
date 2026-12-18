using UnityEngine;

public class OfficeController : MonoBehaviour
{
	private Office office;

	public OfficeScript currentOffice;

	private tk2dSprite officeSprite;

	private bool firstLoad = true;

	private void Start()
	{
		if (currentOffice == null)
		{
			GameObject gameObject = ((GameController.instance.deviceType != DeviceType.iPad) ? (Resources.Load("Prefabs/Office/" + Office.Joe.ToString() + "OfficePrefab") as GameObject) : (Resources.Load("Prefabs/Office_IPAD/" + Office.Joe.ToString() + "OfficePrefab_IPAD") as GameObject));
			if (gameObject != null)
			{
				GameObject gameObject2 = Object.Instantiate(gameObject) as GameObject;
				currentOffice = gameObject2.GetComponent<OfficeScript>();
			}
		}
		officeSprite = GameObject.FindGameObjectWithTag("BackgroundGO").GetComponent<tk2dSprite>();
		MonoBehaviour.print("office sprite:" + officeSprite);
	}

	private void Update()
	{
	}

	public void CheckAndHideWeapon(WeaponType iWeaponType)
	{
		if (currentOffice != null)
		{
			OfficeWeaponScript officeWeaponByType = currentOffice.GetOfficeWeaponByType(iWeaponType);
			if (officeWeaponByType != null)
			{
				officeWeaponByType.OfficeWeaponAction();
			}
		}
	}

	public void DeselectOfficeWeapon(WeaponType iWeaponType)
	{
		if (currentOffice != null)
		{
			OfficeWeaponScript officeWeaponByType = currentOffice.GetOfficeWeaponByType(iWeaponType);
			if (officeWeaponByType != null)
			{
				officeWeaponByType.OfficeWeaponDeselectAction();
			}
		}
	}

	public Office GetCurrentOfficeID()
	{
		return office;
	}

	public void ChangeOffice(StoreItem iStoreItem)
	{
		if (GameController.instance.currentBossRef == null)
		{
			new MessageSpawnBoss(GameController.instance.currentBossRef.costumeType, Vector3.zero);
		}
		MonoBehaviour.print("StoreItem: " + iStoreItem);
		switch (iStoreItem)
		{
		case StoreItem.OfficeJoe:
			MonoBehaviour.print("Office joe called");
			ChangeOffice(Office.Joe, iWithBrightLight: true);
			break;
		case StoreItem.OfficeDmitry:
			ChangeOffice(Office.Dmitry, iWithBrightLight: true);
			break;
		case StoreItem.OfficeDavid:
			ChangeOffice(Office.Sato, iWithBrightLight: true);
			break;
		case StoreItem.OfficeRosenberg:
			ChangeOffice(Office.Rosenberg, iWithBrightLight: true);
			break;
		case StoreItem.OfficeAmber:
			ChangeOffice(Office.Amber, iWithBrightLight: true);
			break;
		case StoreItem.OfficeAmberModern:
			ChangeOffice(Office.AmberModern, iWithBrightLight: true);
			break;
		default:
			MonoBehaviour.print(string.Concat("StoreItem: ", iStoreItem, " is not an office"));
			break;
		}
	}

	public void ChangeOffice(Office iOffice, bool iWithBrightLight)
	{
		if (!firstLoad && office == iOffice)
		{
			MonoBehaviour.print("office == iOffice");
			return;
		}
		firstLoad = false;
		if (iWithBrightLight)
		{
			GameController.instance.ShowBrightLight(0.9f, 0.1f, 0.1f, 0.5f);
		}
		if (currentOffice != null)
		{
			MonoBehaviour.print("Destroying office");
			Object.Destroy(currentOffice.gameObject);
		}
		GameObject gameObject = ((GameController.instance.deviceType != DeviceType.iPad) ? (Resources.Load("Prefabs/Office/" + iOffice.ToString() + "OfficePrefab") as GameObject) : (Resources.Load("Prefabs/Office_IPAD/" + iOffice.ToString() + "OfficePrefab_IPAD") as GameObject));
		if (gameObject != null)
		{
			GameObject gameObject2 = Object.Instantiate(gameObject) as GameObject;
			currentOffice = gameObject2.GetComponent<OfficeScript>();
			office = iOffice;
			GameController.instance.saveFile.lastUsedOffice = iOffice;
		}
	}
}
