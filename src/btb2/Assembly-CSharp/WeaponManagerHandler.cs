using System;
using System.Collections.Generic;
using UnityEngine;

public class WeaponManagerHandler : MonoBehaviour
{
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

	protected float resetTouchTime = 300f;

	protected float resetTouchTimer;

	protected void Update()
	{
		resetTouchTimer += Time.deltaTime;
	}

	public WeaponID GetCurrentWeaponID()
	{
		return currentWeaponID;
	}

	public void SelectWeapon(WeaponID iWeaponID)
	{
		if (currentWeaponID != iWeaponID && iWeaponID != WeaponID.None)
		{
			GameModel.instance.statsHandler.LogFlurryWeaponSelected(iWeaponID);
			DeselectWeapon(currentWeaponID);
			previousWeaponID = currentWeaponID;
			if (iWeaponID == WeaponID.Crayon || iWeaponID == WeaponID.Dart || iWeaponID == WeaponID.ThrowingKnives || iWeaponID == WeaponID.Thumbtack || iWeaponID == WeaponID.Pen)
			{
				GameModel.instance.narrator.PlayMessage(NarratorMessageID.IntroAimWeapon);
			}
			else if (iWeaponID == WeaponID.AK47 || iWeaponID == WeaponID.Aug || iWeaponID == WeaponID.Bazooka || iWeaponID == WeaponID.BB || iWeaponID == WeaponID.ChainGun || iWeaponID == WeaponID.Dredd || iWeaponID == WeaponID.Famas || iWeaponID == WeaponID.M4 || iWeaponID == WeaponID.Magnum || iWeaponID == WeaponID.MP5 || iWeaponID == WeaponID.P90 || iWeaponID == WeaponID.RPG || iWeaponID == WeaponID.Shotgun1 || iWeaponID == WeaponID.Shotgun2 || iWeaponID == WeaponID.Spinfuser || iWeaponID == WeaponID.Uzi || iWeaponID == WeaponID.WaterGun || iWeaponID == WeaponID.NerfGun || iWeaponID == WeaponID.MirroredGun || iWeaponID == WeaponID.Dredd || iWeaponID == WeaponID.BloodGun)
			{
				GameModel.instance.narrator.PlayMessage(NarratorMessageID.IntroGuns);
			}
			else
			{
				switch (iWeaponID)
				{
				case WeaponID.Plates:
				case WeaponID.LightBulbs:
				case WeaponID.LiquorBottles:
				case WeaponID.MingVase:
				case WeaponID.Molotov:
				case WeaponID.PopBottles:
					GameModel.instance.narrator.PlayMessage(NarratorMessageID.IntroPlates);
					break;
				case WeaponID.ExactoKnife:
				case WeaponID.Claw:
					GameModel.instance.narrator.PlayMessage(NarratorMessageID.IntroExactoKnife);
					break;
				case WeaponID.Landmine:
				case WeaponID.Grenade:
				case WeaponID.Banana:
				case WeaponID.StickyBomb:
				case WeaponID.Caltrops:
				case WeaponID.TeethToy:
					GameModel.instance.narrator.PlayMessage(NarratorMessageID.IntroGrenade);
					break;
				case WeaponID.Machete:
				case WeaponID.Pipe:
				case WeaponID.Plank:
					GameModel.instance.narrator.PlayMessage(NarratorMessageID.IntroSilverBlade);
					break;
				case WeaponID.Egg:
					GameModel.instance.narrator.PlayMessage(NarratorMessageID.IntroEggs);
					break;
				case WeaponID.PaintballGun:
				case WeaponID.StakeLauncher:
				case WeaponID.CerebralBore:
				case WeaponID.BladesOfChaos:
				case WeaponID.ChalkBrush:
					GameModel.instance.narrator.PlayMessage(NarratorMessageID.IntroFPSWeapon);
					break;
				case WeaponID.SmashHammer:
				case WeaponID.PepperSpray:
				case WeaponID.FoamFinger:
					GameModel.instance.narrator.PlayMessage(NarratorMessageID.IntroSlashWeapon);
					break;
				case WeaponID.HeroSword:
				case WeaponID.Chainsaw:
				case WeaponID.Crowbar:
				case WeaponID.HandAxe:
				case WeaponID.ChainsawGrenadeLauncher:
				case WeaponID.Taser:
				case WeaponID.Speakers:
				case WeaponID.ThorsHammer:
				case WeaponID.ArabianKnife:
				case WeaponID.GrappleRoundsaw:
				case WeaponID.Spikie:
					GameModel.instance.narrator.PlayMessage(NarratorMessageID.IntroMeleeWeapon);
					break;
				case WeaponID.Bee:
				case WeaponID.HomingMissile:
				case WeaponID.GiantBuddha:
				case WeaponID.IceSpell:
				case WeaponID.EarthSpell:
				case WeaponID.Shark:
				case WeaponID.AutoTurret:
				case WeaponID.Boomerang:
					GameModel.instance.narrator.PlayMessage(NarratorMessageID.IntroTapToCreate);
					break;
				case WeaponID.HammerOfDawn:
				case WeaponID.Nuclear:
				case WeaponID.Fireball:
					GameModel.instance.narrator.PlayMessage(NarratorMessageID.IntroTapAndHold);
					break;
				case WeaponID.FireHydrant:
					GameModel.instance.narrator.PlayMessage(NarratorMessageID.IntroFireHydrant);
					break;
				case WeaponID.SpinningTurret:
					GameModel.instance.narrator.PlayMessage(NarratorMessageID.IntroSpinningTurret);
					break;
				case WeaponID.LaserGrid:
					GameModel.instance.narrator.PlayMessage(NarratorMessageID.IntroLaserGrid);
					break;
				case WeaponID.SpinningTorch:
				case WeaponID.BearTrap:
					GameModel.instance.narrator.PlayMessage(NarratorMessageID.IntroTapAndDragInto);
					break;
				case WeaponID.Cannon:
				case WeaponID.Mortar:
				case WeaponID.MultiRocket:
					GameModel.instance.narrator.PlayMessage(NarratorMessageID.IntroCannon);
					break;
				case WeaponID.Blunderbuss:
					GameModel.instance.narrator.PlayMessage(NarratorMessageID.IntroBlunderbuss);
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
				currentSceneWeaponManager = (UnityEngine.Object.Instantiate(GetWeaponManagerPrefab(iWeaponID)) as GameObject).GetComponent<WeaponManager>();
				currentSceneWeaponManager.InitWeaponManager(iWeaponID);
			}
			allWeaponManagers[iWeaponID] = currentSceneWeaponManager;
		}
		currentWeaponID = iWeaponID;
		MonoBehaviour.print("Selecting weapon:" + iWeaponID);
		if (iWeaponID == WeaponID.FireHydrant && GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective59).objectiveState == ObjectiveState.Locked)
		{
			GameModel.instance.UnlockObjective(ObjectiveID.Objective59);
		}
		else if (iWeaponID == WeaponID.Spikie && GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective72).objectiveState == ObjectiveState.Locked)
		{
			GameModel.instance.UnlockObjective(ObjectiveID.Objective72);
		}
		else if (iWeaponID == WeaponID.IceSpell && GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective64).objectiveState == ObjectiveState.Locked)
		{
			GameModel.instance.UnlockObjective(ObjectiveID.Objective64);
		}
		else if (iWeaponID == WeaponID.Spinfuser && GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective60).objectiveState == ObjectiveState.Locked)
		{
			GameModel.instance.UnlockObjective(ObjectiveID.Objective60);
		}
		else if (iWeaponID == WeaponID.BladesOfChaos && GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective63).objectiveState == ObjectiveState.Locked)
		{
			GameModel.instance.UnlockObjective(ObjectiveID.Objective63);
		}
	}

	public void DeselectWeapon(WeaponID iWeaponID)
	{
		GameModel.instance.statsHandler.LogFlurryWeaponDeselected(iWeaponID);
		if (currentSceneWeaponManager != null)
		{
			currentSceneWeaponManager.DeselectWeaponManager();
		}
		PlayScene.instance.FPSCamera.enabled = false;
	}

	public void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (iTouchType == TouchType.OnBegan || iTouchType == TouchType.OnEnded)
		{
			resetTouchTimer = 0f;
		}
		if (resetTouchTimer < resetTouchTime)
		{
			if (iTouchedGO != null)
			{
				WeaponScript component = iTouchedGO.GetComponent<WeaponScript>();
				if (component != null)
				{
					component.WeaponAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
				}
			}
			if (!(currentSceneWeaponManager != null))
			{
				return;
			}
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
			if (flag)
			{
				currentSceneWeaponManager.WeaponManagerAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
			}
		}
		else
		{
			currentSceneWeaponManager.WeaponManagerAction(iTouchedGO, iBeganPos, iEndedPos, TouchType.OnEnded);
		}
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
		if (previousWeaponID != WeaponID.None && previousWeaponID != 0)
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
		GameObject gameObject = UnityEngine.Object.Instantiate(iPrefab) as GameObject;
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
		GameObject gameObject = UnityEngine.Object.Instantiate(iPrefab) as GameObject;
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
		GameObject gameObject = UnityEngine.Object.Instantiate(iPrefab, iPosition, Quaternion.identity) as GameObject;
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
