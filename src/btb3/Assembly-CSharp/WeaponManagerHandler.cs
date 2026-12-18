using System;
using System.Collections.Generic;
using UnityEngine;

public class WeaponManagerHandler : MonoBehaviour
{
	public delegate void WeaponSelectedDelegate(WeaponID iWeaponID);

	public static int NO_TOUCH_INDEX = -2;

	public static int HACK_TOUCH_INDEX = -3;

	private static int MAX_MISC_GO_COUNT = 50;

	private static int currentMiscGOIndex = 0;

	private static GameObject[] allMiscGOs = new GameObject[MAX_MISC_GO_COUNT];

	private static int MAX_PERMANENT_GO_COUNT = 15;

	private static int currentPermanentGOIndex = 0;

	private static GameObject[] allPermanentWeapons = new GameObject[MAX_PERMANENT_GO_COUNT];

	private static int MAX_TEMPORARY_GO_COUNT = 100;

	private static int currentTemporaryGOIndex = 0;

	private static GameObject[] allTemporaryWeapons = new GameObject[MAX_TEMPORARY_GO_COUNT];

	private Dictionary<WeaponID, WeaponManager> allWeaponManagers = new Dictionary<WeaponID, WeaponManager>();

	private WeaponID currentWeaponID;

	private WeaponID previousWeaponID;

	private WeaponManager currentSceneWeaponManager;

	private bool canDoMultipleWeapons = true;

	public int numWeaponsBeingUsed;

	public static WeaponSelectedDelegate weaponSelectedDelegate;

	public WeaponID GetCurrentWeaponID()
	{
		return currentWeaponID;
	}

	public void SelectWeapon(WeaponID iWeaponID)
	{
		if (currentWeaponID != iWeaponID && iWeaponID != 0)
		{
			DeselectWeapon(currentWeaponID);
			previousWeaponID = currentWeaponID;
			if (GameModel.instance.isGameLoaded)
			{
				switch (iWeaponID)
				{
				case WeaponID.Toothpick:
				case WeaponID.Rocket:
				case WeaponID.GlowingDisc:
				case WeaponID.ThrowingSai:
					HUD.instance.narrator.PlayMessage(NarratorMessageID.IntroAimWeapon);
					break;
				case WeaponID.AK47:
				case WeaponID.SnowballGun:
				case WeaponID.BowAndArrow:
				case WeaponID.PotatoLauncher:
				case WeaponID.Bazooka:
				case WeaponID.SpearGun:
				case WeaponID.Slingshot:
				case WeaponID.TaserGun:
				case WeaponID.AK74:
				case WeaponID.AK74U:
				case WeaponID.AKM:
				case WeaponID.AUGA2:
				case WeaponID.CAR15:
				case WeaponID.DragunovSVD:
				case WeaponID.F2000T:
				case WeaponID.F2000:
				case WeaponID.AUGPara:
				case WeaponID.G36:
				case WeaponID.HK416:
				case WeaponID.HK417:
				case WeaponID.M4CQBR:
				case WeaponID.M4A1SOPMOD:
				case WeaponID.M14:
				case WeaponID.M16A1:
				case WeaponID.M16A2:
				case WeaponID.M16A4:
				case WeaponID.M200:
				case WeaponID.M249:
				case WeaponID.MK14MOD0:
				case WeaponID.MK14MOD1:
				case WeaponID.MK14MOD9:
				case WeaponID.MK46:
				case WeaponID.MP5PDW:
				case WeaponID.MP5A2:
				case WeaponID.MP5A3:
				case WeaponID.MP5K:
				case WeaponID.MP55D3:
				case WeaponID.SCARH:
				case WeaponID.SCARL:
				case WeaponID.MP5:
				case WeaponID.AUG:
				case WeaponID.FAMAS:
				case WeaponID.P90:
				case WeaponID.SCAR:
				case WeaponID.Tommy:
				case WeaponID.Uzi:
				case WeaponID.AA12:
				case WeaponID.XM8:
				case WeaponID.ACR:
				case WeaponID.NailGun:
				case WeaponID.SardineGun:
				case WeaponID.SauceGun:
					HUD.instance.narrator.PlayMessage(NarratorMessageID.IntroGuns);
					break;
				case WeaponID.MingVase:
				case WeaponID.Molotov:
				case WeaponID.Coffee:
				case WeaponID.WoodenCrate:
					HUD.instance.narrator.PlayMessage(NarratorMessageID.IntroPlates);
					break;
				case WeaponID.Grenade:
				case WeaponID.StickyBomb:
				case WeaponID.Landmine:
				case WeaponID.ElectricGrenade:
				case WeaponID.TimeBomb:
				case WeaponID.Dynamite:
				case WeaponID.PopcornGrenade:
				case WeaponID.Dessert:
				case WeaponID.Fruit:
				case WeaponID.RatExplosive:
				case WeaponID.Blowfish:
				case WeaponID.ForeignFood:
					HUD.instance.narrator.PlayMessage(NarratorMessageID.IntroGrenade);
					break;
				case WeaponID.Sharpy:
					HUD.instance.narrator.PlayMessage(NarratorMessageID.IntroExactoKnife);
					break;
				case WeaponID.SpikedBat:
				case WeaponID.TennisRacket:
					HUD.instance.narrator.PlayMessage(NarratorMessageID.IntroSilverBlade);
					break;
				case WeaponID.Card:
					HUD.instance.narrator.PlayMessage(NarratorMessageID.IntroFPSWeapon);
					break;
				case WeaponID.Whip:
				case WeaponID.SamuraiSword:
				case WeaponID.HandSlap:
				case WeaponID.Brander:
				case WeaponID.ForceLightning:
				case WeaponID.SqueakyHammer:
				case WeaponID.FlameThrowerGun:
				case WeaponID.FireExtinguisher:
					HUD.instance.narrator.PlayMessage(NarratorMessageID.IntroSlashWeapon);
					break;
				case WeaponID.Crowbar:
				case WeaponID.Lightsaber:
				case WeaponID.LanceSword:
				case WeaponID.Shovel:
				case WeaponID.BitPickAxe:
					HUD.instance.narrator.PlayMessage(NarratorMessageID.IntroMeleeWeapon);
					break;
				case WeaponID.Nuclear:
					HUD.instance.narrator.PlayMessage(NarratorMessageID.IntroTapAndHold);
					break;
				case WeaponID.FistMissile:
				case WeaponID.SpikyGlove:
				case WeaponID.TubeMan:
				case WeaponID.AttackDrone:
				case WeaponID.HomingMissile:
				case WeaponID.Virus:
				case WeaponID.Fireworks:
				case WeaponID.Meteor:
				case WeaponID.JackBox:
				case WeaponID.Snake:
				case WeaponID.Kamikaze:
				case WeaponID.Cactus:
				case WeaponID.Lightning:
				case WeaponID.Crabs:
				case WeaponID.Zombie:
					HUD.instance.narrator.PlayMessage(NarratorMessageID.IntroTapToCreate);
					break;
				}
			}
			if (allWeaponManagers.ContainsKey(iWeaponID) && allWeaponManagers[iWeaponID] != null)
			{
				currentSceneWeaponManager = allWeaponManagers[iWeaponID];
				PlayScene.instance.FPSCamera.enabled = false;
				currentSceneWeaponManager.ReselectWeaponManager();
			}
			else
			{
				currentSceneWeaponManager = UnityEngine.Object.Instantiate(GetWeaponManagerPrefab(iWeaponID)).GetComponent<WeaponManager>();
				currentSceneWeaponManager.InitWeaponManager(iWeaponID);
			}
			allWeaponManagers[iWeaponID] = currentSceneWeaponManager;
		}
		currentWeaponID = iWeaponID;
		if (weaponSelectedDelegate != null)
		{
			weaponSelectedDelegate(currentWeaponID);
		}
		if (GameModel.isTestMode)
		{
			MonoBehaviour.print("Selecting weapon:" + iWeaponID);
		}
	}

	public void DeselectWeapon(WeaponID iWeaponID)
	{
		if (currentSceneWeaponManager != null)
		{
			currentSceneWeaponManager.DeselectWeaponManager();
		}
	}

	public void WeaponAction(int iTouchIndex, GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (iTouchedGO != null)
		{
			WeaponScript component = iTouchedGO.GetComponent<WeaponScript>();
			if (component != null)
			{
				component.WeaponAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
			}
		}
		if (currentSceneWeaponManager != null)
		{
			bool flag = false;
			if (iTouchedGO != null)
			{
				StageObjectScript component2 = iTouchedGO.GetComponent<StageObjectScript>();
				if (component2 != null && !component2.canClick && !component2.canSwipe && !component2.canApplyStageObject)
				{
					flag = true;
				}
			}
			if (iTouchedGO == null || (iTouchedGO != null && IsPlaySceneDraggingDisabled()) || iTouchType == TouchType.OnEnded)
			{
				flag = true;
			}
			if (flag && iTouchType != TouchType.OnEnded)
			{
				bool flag2 = false;
				foreach (WeaponID key in allWeaponManagers.Keys)
				{
					if (allWeaponManagers[key] != null && allWeaponManagers[key].currentTouchIndex == iTouchIndex)
					{
						CallWeaponManagerAction(allWeaponManagers[key], iTouchIndex, iTouchedGO, iBeganPos, iEndedPos, iTouchType);
						flag2 = true;
						break;
					}
				}
				if (!flag2 && (currentSceneWeaponManager.currentTouchIndex == NO_TOUCH_INDEX || currentSceneWeaponManager.currentTouchIndex == HACK_TOUCH_INDEX))
				{
					CallWeaponManagerAction(currentSceneWeaponManager, iTouchIndex, iTouchedGO, iBeganPos, iEndedPos, iTouchType);
				}
			}
		}
		if (iTouchType != TouchType.OnEnded)
		{
			return;
		}
		foreach (WeaponID key2 in allWeaponManagers.Keys)
		{
			if (allWeaponManagers[key2] != null && allWeaponManagers[key2].currentTouchIndex == iTouchIndex)
			{
				CallWeaponManagerAction(allWeaponManagers[key2], iTouchIndex, iTouchedGO, iBeganPos, iEndedPos, iTouchType);
			}
		}
	}

	private void CallWeaponManagerAction(WeaponManager iWeaponManager, int iTouchIndex, GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (!(iWeaponManager != null))
		{
			return;
		}
		bool flag = true;
		if (iTouchType == TouchType.OnMoved && (iWeaponManager.currentTouchIndex == HACK_TOUCH_INDEX || iWeaponManager.currentTouchIndex == NO_TOUCH_INDEX))
		{
			flag = false;
		}
		if (flag)
		{
			iWeaponManager.WeaponManagerAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
			switch (iTouchType)
			{
			case TouchType.OnBegan:
				iWeaponManager.currentTouchIndex = iTouchIndex;
				iWeaponManager.CheckBottleHack();
				break;
			case TouchType.OnEnded:
				iWeaponManager.currentTouchIndex = NO_TOUCH_INDEX;
				break;
			}
		}
	}

	public float GetWeaponMultitouchNerfAmount()
	{
		int num = Input.touchCount;
		if (PlayScene.instance.GetCurrentBoss() != null && PlayScene.instance.GetCurrentBoss().IsBeingDragged())
		{
			num--;
		}
		if (num < 1)
		{
			num = 1;
		}
		float result = 1f;
		if (num == 2)
		{
			result = 0.6f;
		}
		else if (num == 3)
		{
			result = 0.45f;
		}
		else if (num >= 4)
		{
			result = 0.4f;
		}
		return result;
	}

	public bool IsPlaySceneDraggingDisabled()
	{
		if (currentSceneWeaponManager == null)
		{
			return false;
		}
		return currentSceneWeaponManager.disablePlaySceneDragging;
	}

	public void ResetWeapons()
	{
		DestroyAllWeaponsInArray(allPermanentWeapons);
		DestroyAllWeaponsInArray(allTemporaryWeapons);
		DestroyAllWeaponsInArray(allMiscGOs);
	}

	private void DestroyAllWeaponsInArray(GameObject[] iArray)
	{
		for (int i = 0; i < iArray.Length; i++)
		{
			if (iArray[i] != null)
			{
				WeaponScript component = iArray[i].GetComponent<WeaponScript>();
				if (component != null)
				{
					component.DestroyWeapon();
				}
				else
				{
					UnityEngine.Object.Destroy(iArray[i].gameObject);
				}
			}
		}
	}

	public void SwapPreviousWeapon()
	{
		if (previousWeaponID != 0 && previousWeaponID != WeaponID.StageWeapon)
		{
			SelectWeapon(previousWeaponID);
		}
	}

	public static GameObject GetWeaponManagerPrefab(WeaponID iWeapon)
	{
		string text = Enum.GetName(typeof(WeaponID), iWeapon);
		GameObject gameObject = null;
		string path = "Weapons/" + text + "WeaponManagerPrefab";
		return Resources.Load(path) as GameObject;
	}

	public static GameObject InstantiateWeapon(GameObject iPrefab, bool isPermanent)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(iPrefab);
		if (gameObject == null)
		{
			Debug.LogError("Can't instantiate prefab:" + iPrefab);
		}
		else if (isPermanent)
		{
			RegisterPermanentWeaponGO(gameObject);
		}
		else
		{
			WeaponScript component = gameObject.GetComponent<WeaponScript>();
			if (component == null)
			{
				RegisterMiscGO(gameObject);
			}
			else
			{
				RegisterTemporaryWeaponGO(gameObject);
			}
		}
		return gameObject;
	}

	public static GameObject InstantiateWeapon(GameObject iPrefab)
	{
		if (iPrefab == null)
		{
			Debug.LogError("InstantiateWeapon: iPrefab is NULL!");
			return null;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(iPrefab);
		if (gameObject == null)
		{
			Debug.LogError("Can't instantiate prefab:" + iPrefab);
		}
		else
		{
			WeaponScript component = gameObject.GetComponent<WeaponScript>();
			if (component == null)
			{
				RegisterMiscGO(gameObject);
			}
			else if (component.destroyTime <= 0f)
			{
				RegisterPermanentWeaponGO(gameObject);
			}
			else
			{
				RegisterTemporaryWeaponGO(gameObject);
			}
		}
		return gameObject;
	}

	public static GameObject InstantiateWeapon(GameObject iPrefab, Vector3 iPosition)
	{
		if (iPrefab == null)
		{
			Debug.LogError("InstantiateWeapon: iPrefab is NULL!");
			return null;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(iPrefab, iPosition, Quaternion.identity);
		if (gameObject == null)
		{
			Debug.LogError("Can't instantiate prefab:" + iPrefab);
		}
		else
		{
			WeaponScript component = gameObject.GetComponent<WeaponScript>();
			if (component == null)
			{
				RegisterMiscGO(gameObject);
			}
			else if (component.destroyTime <= 0f)
			{
				RegisterPermanentWeaponGO(gameObject);
			}
			else
			{
				RegisterTemporaryWeaponGO(gameObject);
			}
		}
		return gameObject;
	}

	private static void RegisterMiscGO(GameObject iGO)
	{
		if (allMiscGOs[currentMiscGOIndex] != null)
		{
			UnityEngine.Object.Destroy(allMiscGOs[currentMiscGOIndex]);
		}
		allMiscGOs[currentMiscGOIndex] = iGO;
		currentMiscGOIndex++;
		currentMiscGOIndex %= MAX_MISC_GO_COUNT;
	}

	private static void RegisterPermanentWeaponGO(GameObject iGO)
	{
		if (allPermanentWeapons[currentPermanentGOIndex] != null)
		{
			WeaponScript component = allPermanentWeapons[currentPermanentGOIndex].GetComponent<WeaponScript>();
			if (component != null)
			{
				component.DestroyWeapon();
			}
			else
			{
				UnityEngine.Object.Destroy(allPermanentWeapons[currentPermanentGOIndex]);
			}
		}
		allPermanentWeapons[currentPermanentGOIndex] = iGO;
		currentPermanentGOIndex++;
		currentPermanentGOIndex %= MAX_PERMANENT_GO_COUNT;
	}

	private static void RegisterTemporaryWeaponGO(GameObject iGO)
	{
		if (allTemporaryWeapons[currentTemporaryGOIndex] != null)
		{
			WeaponScript component = allTemporaryWeapons[currentTemporaryGOIndex].GetComponent<WeaponScript>();
			if (component != null)
			{
				component.DestroyWeapon();
			}
			else
			{
				UnityEngine.Object.Destroy(allTemporaryWeapons[currentTemporaryGOIndex]);
			}
		}
		allTemporaryWeapons[currentTemporaryGOIndex] = iGO;
		currentTemporaryGOIndex++;
		currentTemporaryGOIndex %= MAX_TEMPORARY_GO_COUNT;
	}

	public static GameObject RemoveWeaponGO(WeaponID iWeaponID, float iDestroyTime)
	{
		GameObject result = null;
		GameObject[] array = null;
		int num = 0;
		int num2 = 0;
		if (iDestroyTime <= 0f)
		{
			array = allPermanentWeapons;
			num = MAX_PERMANENT_GO_COUNT;
			num2 = currentPermanentGOIndex;
		}
		else
		{
			array = allTemporaryWeapons;
			num = MAX_TEMPORARY_GO_COUNT;
			num2 = currentTemporaryGOIndex;
		}
		for (int i = 0; i < num; i++)
		{
			int num3 = (num2 + i) % num;
			if (array[num3] != null)
			{
				WeaponScript component = array[num3].GetComponent<WeaponScript>();
				if (component != null && component.weaponID == iWeaponID)
				{
					result = array[num3];
					component.DestroyWeapon();
					array[num3] = null;
					break;
				}
			}
		}
		return result;
	}

	public void RemovePermanentWeapon(WeaponID iWeaponID)
	{
		for (int i = 0; i < allPermanentWeapons.Length; i++)
		{
			if (allPermanentWeapons[i] != null)
			{
				WeaponScript component = allPermanentWeapons[i].GetComponent<WeaponScript>();
				if (component != null && component.weaponID == iWeaponID)
				{
					component.DestroyWeapon();
				}
			}
		}
	}
}
