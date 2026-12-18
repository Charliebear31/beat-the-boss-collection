using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeaponController : MonoBehaviour
{
	private Camera sceneCamera;

	private float coolDownTimer;

	private float readyToAutoFireTimer;

	private float swipeTimer;

	private GameObject[] allProjectiles;

	private int currentProjectileCount;

	private int MAX_PROJECTILE_COUNT = 50;

	private float MIN_DISTANCE_TO_AIM = 20f;

	private float LAUNCH_WEAPON_FORCE = 20f;

	private float MAX_SWIPE_TIME = 0.7f;

	private bool touchStartedWithDrag;

	private float MIN_TIME_FOR_PROJECTILE_ARRAY = 5.5f;

	private ArrayList allMeleeWeapons;

	private GameObject currentLauncher;

	private GameObject[] allBullets;

	private int currentBulletIndex;

	private int MAX_BULLET_COUNT = 30;

	public void SelectWeapon(WeaponType iWeapon, WeaponType iCurrentWeapon)
	{
		if (iCurrentWeapon == iWeapon)
		{
			return;
		}
		FlurryAndroid.endTimedEvent("WeaponSelected:" + iCurrentWeapon);
		FlurryAndroid.logEvent("WeaponSelected:" + iWeapon, isTimed: true);
		switch (iWeapon)
		{
		case WeaponType.Tomato:
		case WeaponType.Egg:
		case WeaponType.Kiwi:
			if (GameController.instance.GetTutorialCount(TutorialType.IntroEgg) < 2)
			{
				new MessageShowHint(13, TutorialType.IntroEgg);
			}
			break;
		case WeaponType.Plates:
			if (GameController.instance.GetTutorialCount(TutorialType.IntroPlates) < 1)
			{
				new MessageShowHint(20, TutorialType.IntroPlates);
			}
			break;
		case WeaponType.Handgun:
		case WeaponType.Shotgun:
		case WeaponType.AK47:
		case WeaponType.NailGun:
			if (GameController.instance.GetTutorialCount(TutorialType.IntroGuns) < 2)
			{
				new MessageShowHint(14, TutorialType.IntroGuns);
			}
			break;
		case WeaponType.Grenade:
			if (GameController.instance.GetTutorialCount(TutorialType.IntroGrenade) < 1)
			{
				new MessageShowHint(21, TutorialType.IntroGrenade);
			}
			break;
		case WeaponType.SilverDagger:
			if (GameController.instance.GetTutorialCount(TutorialType.IntroSilverBlade) < 1)
			{
				new MessageShowHint(22, TutorialType.IntroSilverBlade);
			}
			break;
		case WeaponType.Pencil:
		case WeaponType.Pen:
		case WeaponType.Dart:
			if (GameController.instance.GetTutorialCount(TutorialType.IntroDart) < 2)
			{
				new MessageShowHint(2, TutorialType.IntroDart);
			}
			break;
		case WeaponType.RedDagger:
			if (GameController.instance.GetTutorialCount(TutorialType.IntroRedDagger) < 1)
			{
				new MessageShowHint(23, TutorialType.IntroRedDagger);
			}
			break;
		case WeaponType.ExactoKnife:
			if (GameController.instance.GetTutorialCount(TutorialType.IntroExactoKnife) < 1)
			{
				new MessageShowHint(23, TutorialType.IntroExactoKnife);
			}
			break;
		case WeaponType.ChalkEraser:
			if (GameController.instance.GetTutorialCount(TutorialType.IntroEraser) < 1)
			{
				new MessageShowHint(24, TutorialType.IntroEraser);
			}
			break;
		case WeaponType.PostIt:
			if (GameController.instance.GetTutorialCount(TutorialType.IntroPostIt) < 1)
			{
				new MessageShowHint(25, TutorialType.IntroPostIt);
			}
			break;
		case WeaponType.WoodenWheel:
			if (GameController.instance.GetTutorialCount(TutorialType.IntroTortureWheel) < 1)
			{
				new MessageShowHint(28, TutorialType.IntroTortureWheel);
			}
			break;
		case WeaponType.Lightning:
		case WeaponType.Ghost:
			GameController.instance.foregroundController.ShowDarkBackground(0.8f, 0.4f);
			break;
		}
		DeselectWeapon(iCurrentWeapon);
		Debug.Log("Weapon Selected:" + iWeapon);
	}

	public void DeselectWeapon(WeaponType iWeapon)
	{
		switch (iWeapon)
		{
		case WeaponType.Handgun:
		case WeaponType.Shotgun:
		case WeaponType.Flamethrower:
		case WeaponType.AK47:
		case WeaponType.NailGun:
		case WeaponType.RPG:
		case WeaponType.MP7:
		case WeaponType.Magnum:
		case WeaponType.GatlingGun:
		case WeaponType.GasGrenadeGun:
		case WeaponType.BeamGun:
		case WeaponType.HairDryer:
		case WeaponType.Minigun:
			UnityEngine.Object.DestroyObject(currentLauncher);
			currentLauncher = null;
			return;
		case WeaponType.Arrow:
		case WeaponType.Mace:
			return;
		case WeaponType.Lightning:
		case WeaponType.Ghost:
			GameController.instance.foregroundController.ShowDarkBackground(0f, 0.4f);
			return;
		case WeaponType.SniperRifle:
			foreach (GameObject allMeleeWeapon in allMeleeWeapons)
			{
				if (allMeleeWeapon == null || allMeleeWeapon.GetComponent<WeaponScript>().weaponType != iWeapon)
				{
					continue;
				}
				UnityEngine.Object.DestroyObject(allMeleeWeapon);
				break;
			}
			new MessageSniperZoom(base.transform, _zoomIn: false);
			return;
		}
		switch (iWeapon)
		{
		case WeaponType.RedDagger:
		case WeaponType.ExactoKnife:
		case WeaponType.Matches:
		case WeaponType.SlappingHand:
		case WeaponType.Feather:
		case WeaponType.AirStrike:
		case WeaponType.Car:
		case WeaponType.EnergySword:
		case WeaponType.Pitchfork:
		case WeaponType.Shaver:
		case WeaponType.Scissors:
		case WeaponType.BoxingGlove:
		case WeaponType.Scythe:
		case WeaponType.SantaStrike:
		{
			foreach (GameObject allMeleeWeapon2 in allMeleeWeapons)
			{
				if (allMeleeWeapon2 != null)
				{
					WeaponScript component2 = allMeleeWeapon2.GetComponent<WeaponScript>();
					if ((component2 != null) & (component2.weaponType == iWeapon))
					{
						UnityEngine.Object.DestroyObject(allMeleeWeapon2);
						break;
					}
				}
			}
			break;
		}
		case WeaponType.Tank:
		{
			foreach (GameObject allMeleeWeapon3 in allMeleeWeapons)
			{
				if (allMeleeWeapon3 != null)
				{
					WeaponScript component = allMeleeWeapon3.GetComponent<WeaponScript>();
					if (component.weaponType == WeaponType.Tank)
					{
						allMeleeWeapon3.GetComponent<TankWeaponScript>().WeaponDeselectAction();
					}
				}
			}
			break;
		}
		}
	}

	public void WeaponDragEndedOnMenuButton(WeaponType iWeapon)
	{
		foreach (GameObject allMeleeWeapon in allMeleeWeapons)
		{
			if (allMeleeWeapon == null)
			{
				continue;
			}
			WeaponScript component = allMeleeWeapon.GetComponent<WeaponScript>();
			if (component != null && component.weaponType == iWeapon)
			{
				if (iWeapon == WeaponType.SniperRifle)
				{
					DeselectWeapon(WeaponType.SniperRifle);
				}
				allMeleeWeapon.GetComponent<WeaponScript>().DragEndedOnMenuButton();
			}
		}
		if (currentLauncher != null)
		{
			UnityEngine.Object.DestroyObject(currentLauncher);
			currentLauncher = null;
		}
	}

	public void WeaponAction(WeaponType iWeapon, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType, bool isTouchingBoss, BodyPart touchedBoss, bool isDragging)
	{
		if (iWeapon == WeaponType.Thumbtack && GameController.instance.GetTutorialCount(TutorialType.IntroChooseThumbtack) < 1)
		{
			GameController.instance.IncrementTutorialCount(TutorialType.IntroChooseThumbtack);
		}
		if (iTouchType == TouchType.OnBegan)
		{
			touchStartedWithDrag = isDragging;
		}
		if (iWeapon == WeaponType.None || CurrentWeaponCountExistsLimit(iWeapon))
		{
			return;
		}
		if ((iWeapon == WeaponType.Arrow || iWeapon == WeaponType.Thumbtack || iWeapon == WeaponType.Pencil || iWeapon == WeaponType.Pen || iWeapon == WeaponType.Dart || iWeapon == WeaponType.Rocket || iWeapon == WeaponType.Spear || iWeapon == WeaponType.Needle || iWeapon == WeaponType.Plunger || iWeapon == WeaponType.VampireStake || iWeapon == WeaponType.Rose || iWeapon == WeaponType.Icicle) && !isDragging)
		{
			GameObject weaponPrefab = GetWeaponPrefab(iWeapon);
			CreateArrowWeapon(iWeapon, weaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
		}
		else if ((iWeapon == WeaponType.Mace || iWeapon == WeaponType.ButcherKnife || iWeapon == WeaponType.SilverDagger || iWeapon == WeaponType.TableLamp || iWeapon == WeaponType.Keyboard || iWeapon == WeaponType.Chainsaw || iWeapon == WeaponType.WoodenWheel || iWeapon == WeaponType.Storm) && !isDragging)
		{
			GameObject weaponPrefab2 = GetWeaponPrefab(iWeapon);
			CreateMeleeWeapon(iWeapon, weaponPrefab2, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
		}
		else if ((iWeapon == WeaponType.Feather || iWeapon == WeaponType.AirStrike || iWeapon == WeaponType.SantaStrike || iWeapon == WeaponType.Car || iWeapon == WeaponType.Scissors || iWeapon == WeaponType.Shaver || iWeapon == WeaponType.RedDagger || iWeapon == WeaponType.ExactoKnife || iWeapon == WeaponType.SlappingHand) && !isTouchingBoss)
		{
			GameObject iWeaponPrefab = null;
			switch (iWeapon)
			{
			case WeaponType.RedDagger:
			{
				bool isLevelBased7 = true;
				iWeaponPrefab = GetWeaponPrefab(iWeapon, isLevelBased7);
				break;
			}
			case WeaponType.ExactoKnife:
			{
				bool isLevelBased6 = false;
				iWeaponPrefab = GetWeaponPrefab(iWeapon, isLevelBased6);
				break;
			}
			case WeaponType.SlappingHand:
			{
				bool isLevelBased5 = false;
				iWeaponPrefab = GetWeaponPrefab(iWeapon, isLevelBased5);
				break;
			}
			case WeaponType.Shaver:
			{
				bool isLevelBased4 = false;
				iWeaponPrefab = GetWeaponPrefab(iWeapon, isLevelBased4);
				break;
			}
			case WeaponType.AirStrike:
			case WeaponType.Car:
			case WeaponType.SantaStrike:
			{
				bool isLevelBased3 = false;
				iWeaponPrefab = GetWeaponPrefab(iWeapon, isLevelBased3);
				break;
			}
			case WeaponType.Feather:
			{
				bool isLevelBased2 = false;
				iWeaponPrefab = GetWeaponPrefab(iWeapon, isLevelBased2);
				break;
			}
			case WeaponType.Scissors:
			{
				bool isLevelBased = false;
				iWeaponPrefab = GetWeaponPrefab(iWeapon, isLevelBased);
				break;
			}
			}
			CreateSlashWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isDragging);
		}
		else if ((iWeapon == WeaponType.SniperRifle || iWeapon == WeaponType.BoxingGlove || iWeapon == WeaponType.Claw || iWeapon == WeaponType.Lightning) && !isDragging)
		{
			GameObject gameObject = null;
			switch (iWeapon)
			{
			case WeaponType.Claw:
			{
				bool isLevelBased11 = false;
				gameObject = GetWeaponPrefab(iWeapon, isLevelBased11);
				CreateClawWeapon(iWeapon, gameObject, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isDragging);
				break;
			}
			case WeaponType.Lightning:
			{
				bool isLevelBased10 = false;
				gameObject = GetWeaponPrefab(iWeapon, isLevelBased10);
				CreateLightningWeapon(iWeapon, gameObject, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isDragging);
				break;
			}
			case WeaponType.SniperRifle:
			{
				bool isLevelBased9 = false;
				gameObject = GetWeaponPrefab(iWeapon, isLevelBased9);
				CreateSniperRifleWeapon(iWeapon, gameObject, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isDragging);
				break;
			}
			case WeaponType.BoxingGlove:
			{
				bool isLevelBased8 = false;
				gameObject = GetWeaponPrefab(iWeapon, isLevelBased8);
				CreateBoxingGloveWeapon(iWeapon, gameObject, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isDragging);
				break;
			}
			}
		}
		else if ((iWeapon == WeaponType.Handgun || iWeapon == WeaponType.Shotgun || iWeapon == WeaponType.AK47 || iWeapon == WeaponType.Magnum || iWeapon == WeaponType.BeamGun || iWeapon == WeaponType.RPG || iWeapon == WeaponType.Crossbow || iWeapon == WeaponType.NailGun || iWeapon == WeaponType.FireArrow || iWeapon == WeaponType.Shockwave || iWeapon == WeaponType.Minigun || iWeapon == WeaponType.HairDryer || iWeapon == WeaponType.CandyCaneShotgun) && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab3 = GetWeaponPrefab(iWeapon);
			GameObject launcherPrefab = GetLauncherPrefab(iWeapon);
			CreateLauncherAndBulletWeapon(iWeapon, launcherPrefab, weaponPrefab3, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
		}
		else if ((iWeapon == WeaponType.Egg || iWeapon == WeaponType.Tomato || iWeapon == WeaponType.Watermelon || iWeapon == WeaponType.Apple || iWeapon == WeaponType.Pineapple || iWeapon == WeaponType.Kiwi || iWeapon == WeaponType.WaterBalloon || iWeapon == WeaponType.GasTank || iWeapon == WeaponType.Balls || iWeapon == WeaponType.Piranha || iWeapon == WeaponType.Skull || iWeapon == WeaponType.MarioPlant || iWeapon == WeaponType.GiantPumpkin || iWeapon == WeaponType.Gum || iWeapon == WeaponType.SnowBall || iWeapon == WeaponType.Ornaments || iWeapon == WeaponType.Kimchi) && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab4 = GetWeaponPrefab(iWeapon);
			CreateFruitWeapon(iWeapon, weaponPrefab4, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
		}
		else if (iWeapon == WeaponType.Cake && !isTouchingBoss && !isDragging)
		{
			CreateDessertWeapon(iWeapon, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
		}
		else if (iWeapon == WeaponType.ValentineCrap && !isTouchingBoss && !isDragging)
		{
			CreateValentineCrapWeapon(iWeapon, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
		}
		else if (iWeapon == WeaponType.HomingMissile && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab5 = GetWeaponPrefab(iWeapon);
			CreateHomingMissileWeapon(iWeapon, weaponPrefab5, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
		}
		else if ((iWeapon == WeaponType.HeartSpell || iWeapon == WeaponType.Bees || iWeapon == WeaponType.FluVirus) && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab6 = GetWeaponPrefab(iWeapon);
			CreateFluVirusWeapon(iWeapon, weaponPrefab6, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
		}
		else if ((iWeapon == WeaponType.Paper || iWeapon == WeaponType.ChalkEraser) && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab7 = GetWeaponPrefab(iWeapon);
			CreateChalkWeapon(iWeapon, weaponPrefab7, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
		}
		if (iWeapon == WeaponType.Landmine && !isTouchingBoss && !isDragging && iTouchType == TouchType.OnBegan)
		{
			GameObject weaponPrefab8 = GetWeaponPrefab(iWeapon);
			CreateLandmineWeapon(iWeapon, weaponPrefab8, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
			return;
		}
		if ((iWeapon == WeaponType.Grenade || iWeapon == WeaponType.Dynamite || iWeapon == WeaponType.StickyBomb || iWeapon == WeaponType.MiniBombs) && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab9 = GetWeaponPrefab(iWeapon);
			CreateGrenadeWeapon(iWeapon, weaponPrefab9, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
			return;
		}
		if (iWeapon == WeaponType.PumpkinGrenade && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab10 = GetWeaponPrefab(iWeapon);
			CreatePumpkinGrenadeWeapon(iWeapon, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
			return;
		}
		if (iWeapon == WeaponType.Machete && !isDragging && iTouchType == TouchType.OnBegan)
		{
			int num = 0;
			foreach (GameObject allMeleeWeapon in allMeleeWeapons)
			{
				if (!(allMeleeWeapon == null) && allMeleeWeapon.GetComponent<WeaponScript>().weaponType == iWeapon)
				{
					num++;
					if (num >= 3)
					{
						break;
					}
				}
			}
			MonoBehaviour.print("weapon count:" + num);
			int weaponLevel = GetWeaponLevel(iWeapon);
			if (num <= weaponLevel)
			{
				GameObject weaponPrefab11 = GetWeaponPrefab(iWeapon);
				CreateWeapon(iWeapon, weaponPrefab11, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			}
			return;
		}
		if (iWeapon == WeaponType.CoinToss && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab12 = GetWeaponPrefab(iWeapon);
			CreateCoinWeapon(iWeapon, weaponPrefab12, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
			return;
		}
		if (iWeapon == WeaponType.Pop && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab13 = GetWeaponPrefab(iWeapon);
			CreatePopWeapon(iWeapon, weaponPrefab13, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
			return;
		}
		if (iWeapon == WeaponType.Club && !isDragging && iTouchType == TouchType.OnBegan)
		{
			GameObject iWeaponPrefab2 = null;
			CreateClubWeapon(iWeapon, iWeaponPrefab2, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
			return;
		}
		if (iWeapon == WeaponType.Phone && !isDragging)
		{
			GameObject iWeaponPrefab3 = null;
			CreatePhoneWeapon(iWeapon, iWeaponPrefab3, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
			return;
		}
		if (iWeapon == WeaponType.FlamingBottle && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab14 = GetWeaponPrefab(iWeapon);
			CreateFlamingBottleWeapon(iWeapon, weaponPrefab14, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
			return;
		}
		if (iWeapon == WeaponType.Plates && !isTouchingBoss && !isDragging)
		{
			GameObject gameObject3 = null;
			float value = Random.value;
			gameObject3 = (((double)value < 0.25) ? (Resources.Load("Prefabs/Weapon Prefabs/Plates1Prefab") as GameObject) : (((double)value < 0.5) ? (Resources.Load("Prefabs/Weapon Prefabs/Plates2Prefab") as GameObject) : ((!((double)value < 0.75)) ? (Resources.Load("Prefabs/Weapon Prefabs/Plates4Prefab") as GameObject) : (Resources.Load("Prefabs/Weapon Prefabs/Plates3Prefab") as GameObject))));
			CreatePlatesWeapon(iWeapon, gameObject3, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
			return;
		}
		if (iWeapon == WeaponType.BowlingBall && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab15 = GetWeaponPrefab(iWeapon);
			CreateBowlingBallWeapon(iWeapon, weaponPrefab15, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition, iTouchType);
			return;
		}
		if (iWeapon == WeaponType.AnnoyingWife && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab16 = GetWeaponPrefab(iWeapon);
			CreateAnnoyingWife(iWeapon, weaponPrefab16, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isDragging);
			return;
		}
		if (iWeapon == WeaponType.EvilSatoSan && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab17 = GetWeaponPrefab(iWeapon);
			CreateEvilSatoSan(iWeapon, weaponPrefab17, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isDragging);
			return;
		}
		if (iWeapon == WeaponType.Psy && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab18 = GetWeaponPrefab(iWeapon);
			CreatePsy(iWeapon, weaponPrefab18, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isDragging);
			return;
		}
		if (iWeapon == WeaponType.Shuriken && !isTouchingBoss && !isDragging && iTouchType == TouchType.OnEnded)
		{
			GameObject iWeaponPrefab4 = Resources.Load("Prefabs/Weapon Prefabs/ShurikenPrefab") as GameObject;
			CreateWeapon(iWeapon, iWeaponPrefab4, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			return;
		}
		if (iWeapon == WeaponType.Bat && !isTouchingBoss && !isDragging && iTouchType == TouchType.OnEnded)
		{
			GameObject iWeaponPrefab5 = Resources.Load("Prefabs/Weapon Prefabs/BatPrefab") as GameObject;
			CreateBatWeapon(iWeapon, iWeaponPrefab5, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition, iTouchType);
			return;
		}
		if (iWeapon == WeaponType.Rock && !isTouchingBoss && !isDragging)
		{
			GameObject iWeaponPrefab6 = Resources.Load("Prefabs/Weapon Prefabs/RockPrefab") as GameObject;
			CreatePlatesWeapon(iWeapon, iWeaponPrefab6, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
			return;
		}
		switch (iWeapon)
		{
		case WeaponType.PostIt:
		{
			GameObject weaponPrefab20 = GetWeaponPrefab(iWeapon);
			CreatePostItWeapon(iWeapon, weaponPrefab20, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isTouchingBoss, touchedBoss);
			return;
		}
		case WeaponType.Fart:
		{
			GameObject weaponPrefab25 = GetWeaponPrefab(iWeapon, isLevelBased: true);
			CreateFartWeapon(iWeapon, weaponPrefab25, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isDragging);
			return;
		}
		case WeaponType.Kiss:
		{
			GameObject weaponPrefab24 = GetWeaponPrefab(iWeapon, isLevelBased: false);
			CreateKissWeapon(iWeapon, weaponPrefab24, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isDragging);
			return;
		}
		case WeaponType.Ghost:
		{
			GameObject weaponPrefab23 = GetWeaponPrefab(iWeapon, isLevelBased: false);
			CreateGhostWeapon(iWeapon, weaponPrefab23, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isDragging);
			return;
		}
		case WeaponType.PaintballGun:
		{
			GameObject weaponPrefab22 = GetWeaponPrefab(iWeapon, isLevelBased: false);
			CreatePaintballGunWeapon(iWeapon, weaponPrefab22, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isDragging);
			return;
		}
		case WeaponType.Crows:
		{
			GameObject weaponPrefab21 = GetWeaponPrefab(iWeapon, isLevelBased: false);
			CreateCrowsWeapon(iWeapon, weaponPrefab21, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isDragging);
			return;
		}
		case WeaponType.Matches:
			if (!isTouchingBoss)
			{
				GameObject weaponPrefab19 = GetWeaponPrefab(iWeapon);
				CreateSlashWeapon(iWeapon, weaponPrefab19, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isDragging);
				return;
			}
			break;
		}
		if (iWeapon == WeaponType.Flamethrower && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab26 = GetWeaponPrefab(iWeapon);
			GameObject launcherPrefab2 = GetLauncherPrefab(iWeapon, GetWeaponLevel(iWeapon));
			CreateLauncherAndBulletWeapon(iWeapon, launcherPrefab2, weaponPrefab26, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
		}
		else if (iWeapon == WeaponType.Firecracker && !isTouchingBoss && !isDragging && iTouchType != 0)
		{
			GameObject weaponPrefab27 = GetWeaponPrefab("FirecrackerHandlePrefab");
			if (weaponPrefab27 != null)
			{
				CreateFirecrackerWeapon(iWeapon, weaponPrefab27, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
			}
		}
		else if (iWeapon == WeaponType.MarioPlant && !isTouchingBoss && !isDragging)
		{
			GameObject iWeaponPrefab7 = null;
			CreateMarioPlantWeapon(iWeapon, iWeaponPrefab7, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
		}
		else if (iWeapon == WeaponType.EnergySword && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab28 = GetWeaponPrefab(iWeapon);
			CreateEnergySwordWeapon(iWeapon, weaponPrefab28, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isDragging);
		}
		else if (iWeapon == WeaponType.Scythe && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab29 = GetWeaponPrefab(iWeapon);
			CreateEnergySwordWeapon(iWeapon, weaponPrefab29, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isDragging);
		}
		else if (iWeapon == WeaponType.HoveringMissile && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab30 = GetWeaponPrefab(iWeapon);
			CreateHoveringMissileWeapon(iWeapon, weaponPrefab30, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
		}
		else if (iWeapon == WeaponType.GiantShuriken && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab31 = GetWeaponPrefab(iWeapon);
			CreateGiantShurikenWeapon(iWeapon, weaponPrefab31, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
		}
		else if (iWeapon == WeaponType.ChargableFireball && !isTouchingBoss && !isDragging)
		{
			GameObject weaponPrefab32 = GetWeaponPrefab(iWeapon);
			CreateChargableFireBall(iWeapon, weaponPrefab32, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
		}
		else if (iWeapon == WeaponType.Pitchfork && !isDragging)
		{
			GameObject weaponPrefab33 = GetWeaponPrefab(iWeapon);
			CreatePitchforkWeapon(iWeapon, weaponPrefab33, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isDragging);
		}
		else if (iWeapon == WeaponType.Tank && !isTouchingBoss)
		{
			GameObject weaponPrefab34 = GetWeaponPrefab(iWeapon);
			CreateTankWeapon(iWeapon, weaponPrefab34, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType, isDragging);
		}
	}

	private GameObject CreateArrowWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		ArrowWeaponScript component = iWeaponPrefab.GetComponent<ArrowWeaponScript>();
		int num = GetWeaponLevel(iWeapon);
		if (num == -1)
		{
			num = component.currentLevel;
		}
		float num2 = component.COOL_DOWN_RAPID_CLICK[num];
		float aUTO_FIRE_WAIT = component.AUTO_FIRE_WAIT;
		float num3 = component.COOL_DOWN_AUTO_FIRE[num];
		if (iTouchType == TouchType.OnBegan)
		{
			readyToAutoFireTimer = aUTO_FIRE_WAIT;
		}
		else if (!(coolDownTimer > 0f))
		{
			bool flag = false;
			switch (iTouchType)
			{
			case TouchType.OnMoved:
			case TouchType.OnStationary:
				if (readyToAutoFireTimer < 0f)
				{
					flag = true;
					coolDownTimer = num3;
				}
				break;
			case TouchType.OnEnded:
				if (readyToAutoFireTimer > 0f)
				{
					flag = true;
					coolDownTimer = num2;
				}
				break;
			}
			if (flag)
			{
				return CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			}
		}
		return null;
	}

	private GameObject CreateMeleeWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		bool flag = false;
		foreach (GameObject allMeleeWeapon in allMeleeWeapons)
		{
			if (allMeleeWeapon == null || allMeleeWeapon.GetComponent<WeaponScript>().weaponType != iWeapon)
			{
				continue;
			}
			flag = true;
			break;
		}
		if (!flag)
		{
			return CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
		}
		return null;
	}

	private GameObject CreateFluVirusWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		GameObject gameObject = null;
		Vector3 weaponPositionByClick = GetWeaponPositionByClick(iTouchEndedPosition);
		Vector3 iTouchEndedPosition2 = iTouchEndedPosition;
		Vector3 iTouchBeganPosition2 = new Vector3(0f - iTouchEndedPosition.x, 0f - iTouchEndedPosition.y, iTouchEndedPosition.z);
		float num = 3000f;
		Quaternion quaternion = Quaternion.AngleAxis(180f * (Random.value - 0.5f), Vector3.forward);
		Vector3 vector = Vector3.up * num;
		vector = quaternion * vector;
		iTouchBeganPosition2 -= vector;
		return CreateArrowWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition2, iTouchEndedPosition2, iBodyPosition, iHeadPosition, iTouchType);
	}

	private GameObject CreateHomingMissileWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		GameObject gameObject = null;
		Vector3 weaponPositionByClick = GetWeaponPositionByClick(iTouchEndedPosition);
		Vector3 vector = iTouchEndedPosition;
		Vector3 iTouchBeganPosition2 = new Vector3(30f, 0f - iTouchEndedPosition.y, iTouchEndedPosition.z);
		float num = 30f;
		float num2 = 30f;
		if (iHeadPosition.x > weaponPositionByClick.x)
		{
			iTouchBeganPosition2 = new Vector3(200f, 0f - iTouchEndedPosition.y, iTouchEndedPosition.z);
			num *= -1f;
		}
		if (iHeadPosition.y > weaponPositionByClick.y)
		{
			num2 *= -1f;
		}
		gameObject = CreateArrowWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition2, vector, iBodyPosition, iHeadPosition, iTouchType);
		if (gameObject != null)
		{
			iTouchBeganPosition2 = new Vector3(iTouchBeganPosition.x - num, iTouchBeganPosition.y + num2, iTouchBeganPosition.z);
			if (!CurrentWeaponCountExistsLimit(WeaponType.HomingMissile))
			{
				CreateWeapon(iWeapon, iWeaponPrefab, vector, iTouchBeganPosition2, iHeadPosition, iBodyPosition);
			}
			iTouchBeganPosition2 = new Vector3(iTouchBeganPosition.x + num, iTouchBeganPosition.y - num2, iTouchBeganPosition.z);
			if (!CurrentWeaponCountExistsLimit(WeaponType.HomingMissile))
			{
				CreateWeapon(iWeapon, iWeaponPrefab, vector, iTouchBeganPosition2, iHeadPosition, iBodyPosition);
			}
		}
		return gameObject;
	}

	private GameObject CreatePostItWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType, bool isTouchingBoss, BodyPart touchedBody)
	{
		GameObject gameObject = null;
		PostItWeaponScript component = iWeaponPrefab.GetComponent<PostItWeaponScript>();
		int num = GetWeaponLevel(iWeapon);
		if (num == -1)
		{
			num = component.currentLevel;
		}
		float num2 = component.COOL_DOWN_RAPID_CLICK[num];
		if (iTouchType == TouchType.OnBegan && coolDownTimer <= 0f)
		{
			coolDownTimer = num2;
			gameObject = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			if (gameObject == null)
			{
				return null;
			}
			GameObject gameObject2 = PlaySceneController.PickObject(Camera.main, iTouchBeganPosition);
			if (gameObject2 != null)
			{
				gameObject.GetComponent<PostItWeaponScript>().GlueOnObject(gameObject2);
			}
			else
			{
				Vector3 position = gameObject.transform.position;
				position.z = -0.01f;
				gameObject.transform.position = position;
			}
			float num3 = 20f;
			Vector3 zero = Vector3.zero;
			zero.z = Random.Range(0f - num3, num3);
			gameObject.transform.eulerAngles = zero;
			PostItWeaponScript component2 = gameObject.GetComponent<PostItWeaponScript>();
			GameObject previousPostIt = GetPreviousPostIt(component2.IsGluedOnObject());
			if (previousPostIt != null)
			{
				Vector3 position2 = gameObject.transform.position;
				if (isTouchingBoss)
				{
					gameObject.transform.position = new Vector3(position2.x, position2.y, previousPostIt.transform.position.z - 0.0025f);
				}
				else
				{
					gameObject.transform.position = new Vector3(position2.x, position2.y, previousPostIt.transform.position.z - 0.0025f);
				}
			}
		}
		return gameObject;
	}

	private GameObject CreateLightningWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType, bool isDragging)
	{
		GameObject gameObject = null;
		bool flag = false;
		foreach (GameObject allMeleeWeapon in allMeleeWeapons)
		{
			if (allMeleeWeapon == null || allMeleeWeapon.GetComponent<WeaponScript>().weaponType != iWeapon)
			{
				continue;
			}
			flag = true;
			gameObject = allMeleeWeapon;
			break;
		}
		bool flag2 = false;
		if (!flag)
		{
			gameObject = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			flag2 = true;
		}
		else
		{
			flag2 = true;
		}
		if (flag2)
		{
			gameObject.GetComponent<LightningWeaponScript>().WeaponAction(iTouchEndedPosition, iTouchType);
		}
		return gameObject;
	}

	private GameObject CreateSniperRifleWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType, bool isDragging)
	{
		GameObject gameObject = null;
		bool flag = false;
		foreach (GameObject allMeleeWeapon in allMeleeWeapons)
		{
			if (allMeleeWeapon == null || allMeleeWeapon.GetComponent<WeaponScript>().weaponType != iWeapon)
			{
				continue;
			}
			flag = true;
			gameObject = allMeleeWeapon;
			break;
		}
		bool flag2 = false;
		if (!flag)
		{
			gameObject = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			new MessageSniperZoom(gameObject.transform, _zoomIn: true);
			MonoBehaviour.print("Creating Sniper Rifle");
			flag2 = true;
		}
		else
		{
			flag2 = true;
		}
		if (flag2)
		{
			gameObject.GetComponent<SniperRifleWeaponScript>().WeaponAction(iTouchEndedPosition, iTouchType);
		}
		return gameObject;
	}

	private GameObject CreateCrowsWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType, bool isDragging)
	{
		CrowsWeaponScript component = iWeaponPrefab.GetComponent<CrowsWeaponScript>();
		GameObject gameObject = null;
		int num = GetWeaponLevel(iWeapon);
		if (num == -1)
		{
			num = component.currentLevel;
		}
		float num2 = component.COOL_DOWN_RAPID_CLICK[num];
		if (coolDownTimer <= 0f)
		{
			coolDownTimer = num2;
			gameObject = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			CrowsWeaponScript component2 = gameObject.GetComponent<CrowsWeaponScript>();
			component2.WeaponAction(iTouchEndedPosition, iTouchType);
			if (gameObject == null)
			{
				return null;
			}
		}
		return gameObject;
	}

	private GameObject CreatePaintballGunWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType, bool isDragging)
	{
		PaintballGunWeaponScript component = iWeaponPrefab.GetComponent<PaintballGunWeaponScript>();
		GameObject gameObject = null;
		int num = GetWeaponLevel(iWeapon);
		if (num == -1)
		{
			num = component.currentLevel;
		}
		if (iTouchType == TouchType.OnBegan)
		{
			readyToAutoFireTimer = 0.3f;
		}
		else if (!(coolDownTimer > 0f))
		{
			bool flag = false;
			switch (iTouchType)
			{
			case TouchType.OnMoved:
			case TouchType.OnStationary:
				if (readyToAutoFireTimer < 0f)
				{
					flag = true;
					coolDownTimer = component.COOL_DOWN_HOLD[num];
				}
				break;
			case TouchType.OnEnded:
				if (readyToAutoFireTimer > 0f)
				{
					flag = true;
					coolDownTimer = component.COOL_DOWN_RAPID_CLICK[num];
				}
				break;
			}
			if (flag)
			{
				gameObject = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
				if (gameObject == null)
				{
					return null;
				}
				GameObject iSplashObject = PlaySceneController.PickObject(Camera.main, iTouchEndedPosition);
				gameObject.GetComponent<PaintballGunWeaponScript>().SplashOnObject(iSplashObject);
			}
		}
		return gameObject;
	}

	private GameObject CreateFartWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType, bool isDragging)
	{
		FartWeaponScript component = iWeaponPrefab.GetComponent<FartWeaponScript>();
		GameObject gameObject = null;
		int num = GetWeaponLevel(iWeapon);
		if (num == -1)
		{
			num = component.currentLevel;
		}
		float num2 = component.COOL_DOWN_RAPID_CLICK[num];
		if (iTouchType == TouchType.OnBegan && coolDownTimer <= 0f)
		{
			coolDownTimer = num2;
			gameObject = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			if (gameObject == null)
			{
				return null;
			}
		}
		return gameObject;
	}

	private GameObject CreateKissWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType, bool isDragging)
	{
		KissWeaponScript component = iWeaponPrefab.GetComponent<KissWeaponScript>();
		GameObject gameObject = null;
		int num = GetWeaponLevel(iWeapon);
		if (num == -1)
		{
			num = component.currentLevel;
		}
		float num2 = component.COOL_DOWN_RAPID_CLICK[num];
		if (iTouchType == TouchType.OnBegan && coolDownTimer <= 0f)
		{
			coolDownTimer = num2;
			gameObject = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			if (gameObject == null)
			{
				return null;
			}
		}
		return gameObject;
	}

	private GameObject CreateGhostWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType, bool isDragging)
	{
		GhostWeaponScript component = iWeaponPrefab.GetComponent<GhostWeaponScript>();
		GameObject gameObject = null;
		int num = GetWeaponLevel(iWeapon);
		if (num == -1)
		{
			num = component.currentLevel;
		}
		float num2 = component.COOL_DOWN_RAPID_CLICK[num];
		if (iTouchType == TouchType.OnBegan && coolDownTimer <= 0f)
		{
			coolDownTimer = num2;
			gameObject = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			if (gameObject == null)
			{
				return null;
			}
		}
		return gameObject;
	}

	private GameObject CreateClawWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType, bool isDragging)
	{
		GameObject gameObject = null;
		bool flag = false;
		foreach (GameObject allMeleeWeapon in allMeleeWeapons)
		{
			if (allMeleeWeapon == null || allMeleeWeapon.GetComponent<WeaponScript>().weaponType != iWeapon)
			{
				continue;
			}
			flag = true;
			gameObject = allMeleeWeapon;
			break;
		}
		if (!flag)
		{
			gameObject = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			gameObject.GetComponent<ClawWeaponScript>().WeaponAction(iTouchEndedPosition, iTouchType);
		}
		else
		{
			gameObject.GetComponent<ClawWeaponScript>().WeaponAction(iTouchEndedPosition, iTouchType);
		}
		return gameObject;
	}

	private GameObject CreateBoxingGloveWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType, bool isDragging)
	{
		GameObject gameObject = null;
		bool flag = false;
		foreach (GameObject allMeleeWeapon in allMeleeWeapons)
		{
			if (allMeleeWeapon == null || allMeleeWeapon.GetComponent<WeaponScript>().weaponType != iWeapon)
			{
				continue;
			}
			flag = true;
			gameObject = allMeleeWeapon;
			break;
		}
		if (!flag)
		{
			gameObject = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			gameObject.GetComponent<BoxingGloveWeaponScript>().WeaponAction(iTouchEndedPosition, iTouchType);
		}
		else
		{
			gameObject.GetComponent<BoxingGloveWeaponScript>().WeaponAction(iTouchEndedPosition, iTouchType);
		}
		return gameObject;
	}

	private GameObject CreateSlashWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType, bool isDragging)
	{
		GameObject gameObject = null;
		bool flag = false;
		foreach (GameObject allMeleeWeapon in allMeleeWeapons)
		{
			if (allMeleeWeapon == null || allMeleeWeapon.GetComponent<WeaponScript>().weaponType != iWeapon)
			{
				continue;
			}
			flag = true;
			gameObject = allMeleeWeapon;
			break;
		}
		if (!flag)
		{
			gameObject = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
		}
		else if (!isDragging)
		{
			gameObject.GetComponent<SlashWeaponScript>().WeaponAction(iTouchEndedPosition, iTouchType);
		}
		return gameObject;
	}

	private GameObject CreateAnnoyingWife(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType, bool isDragging)
	{
		GameObject gameObject = null;
		bool flag = false;
		foreach (GameObject allMeleeWeapon in allMeleeWeapons)
		{
			if (allMeleeWeapon == null || allMeleeWeapon.GetComponent<WeaponScript>().weaponType != iWeapon)
			{
				continue;
			}
			flag = true;
			gameObject = allMeleeWeapon;
			break;
		}
		iTouchEndedPosition.y += 300f;
		if (!flag)
		{
			gameObject = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
		}
		else if (!isDragging)
		{
			gameObject.GetComponent<SlashWeaponScript>().WeaponAction(iTouchEndedPosition, iTouchType);
		}
		if (Random.Range(0, 100) < 50)
		{
			gameObject.GetComponent<AnnoyingWifeWeaponScript>().rightHandRef.GetComponent<Rigidbody>().AddForce(500f, 0f, 0f);
			gameObject.GetComponent<AnnoyingWifeWeaponScript>().leftHandRef.GetComponent<Rigidbody>().AddForce(500f, 0f, 0f);
		}
		else
		{
			gameObject.GetComponent<AnnoyingWifeWeaponScript>().rightHandRef.GetComponent<Rigidbody>().AddForce(-500f, 0f, 0f);
			gameObject.GetComponent<AnnoyingWifeWeaponScript>().leftHandRef.GetComponent<Rigidbody>().AddForce(-500f, 0f, 0f);
		}
		return gameObject;
	}

	private GameObject CreateEvilSatoSan(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType, bool isDragging)
	{
		GameObject gameObject = null;
		return CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
	}

	private GameObject CreatePsy(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType, bool isDragging)
	{
		GameObject gameObject = null;
		return CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
	}

	private GameObject CreateTankWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType, bool isDragging)
	{
		GameObject gameObject = null;
		bool flag = false;
		foreach (GameObject allMeleeWeapon in allMeleeWeapons)
		{
			if (allMeleeWeapon == null || allMeleeWeapon.GetComponent<WeaponScript>().weaponType != iWeapon)
			{
				continue;
			}
			flag = true;
			gameObject = allMeleeWeapon;
			break;
		}
		if (!flag)
		{
			gameObject = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
		}
		else if (!isDragging)
		{
			gameObject.GetComponent<TankWeaponScript>().WeaponAction(iTouchEndedPosition, iTouchType);
		}
		return gameObject;
	}

	private GameObject CreatePitchforkWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType, bool isDragging)
	{
		int weaponLevel = GetWeaponLevel(iWeapon);
		GameObject gameObject = null;
		GameObject gameObject2 = null;
		GameObject gameObject3 = null;
		GameObject gameObject4 = null;
		foreach (GameObject allMeleeWeapon in allMeleeWeapons)
		{
			if (!(allMeleeWeapon == null) && allMeleeWeapon.GetComponent<WeaponScript>().weaponType == WeaponType.Pitchfork)
			{
				if (allMeleeWeapon.GetComponent<PitchforkWeaponScript>().subType == 0)
				{
					gameObject = allMeleeWeapon;
				}
				else if (allMeleeWeapon.GetComponent<PitchforkWeaponScript>().subType == 1)
				{
					gameObject2 = allMeleeWeapon;
				}
				else if (allMeleeWeapon.GetComponent<PitchforkWeaponScript>().subType == 2)
				{
					gameObject3 = allMeleeWeapon;
				}
			}
		}
		bool flag = gameObject != null && gameObject.GetComponent<PitchforkWeaponScript>().isBossStabbed();
		bool flag2 = gameObject2 != null && gameObject2.GetComponent<PitchforkWeaponScript>().isBossStabbed();
		bool flag3 = gameObject3 != null && gameObject3.GetComponent<PitchforkWeaponScript>().isBossStabbed();
		bool flag4 = gameObject != null && gameObject.GetComponent<PitchforkWeaponScript>().isHoldingPitchfork();
		bool flag5 = gameObject2 != null && gameObject2.GetComponent<PitchforkWeaponScript>().isHoldingPitchfork();
		bool flag6 = gameObject3 != null && gameObject3.GetComponent<PitchforkWeaponScript>().isHoldingPitchfork();
		bool flag7 = gameObject != null && gameObject.GetComponent<PitchforkWeaponScript>().isPitchforkSelected();
		bool flag8 = gameObject2 != null && gameObject2.GetComponent<PitchforkWeaponScript>().isPitchforkSelected();
		bool flag9 = gameObject3 != null && gameObject3.GetComponent<PitchforkWeaponScript>().isPitchforkSelected();
		bool flag10 = (gameObject != null && gameObject.GetComponent<PitchforkWeaponScript>().subType == 0) || (gameObject2 != null && gameObject2.GetComponent<PitchforkWeaponScript>().subType == 0) || (gameObject3 != null && gameObject3.GetComponent<PitchforkWeaponScript>().subType == 0);
		bool flag11 = (gameObject != null && gameObject.GetComponent<PitchforkWeaponScript>().subType == 1) || (gameObject2 != null && gameObject2.GetComponent<PitchforkWeaponScript>().subType == 1) || (gameObject3 != null && gameObject3.GetComponent<PitchforkWeaponScript>().subType == 1);
		bool flag12 = (gameObject != null && gameObject.GetComponent<PitchforkWeaponScript>().subType == 2) || (gameObject2 != null && gameObject2.GetComponent<PitchforkWeaponScript>().subType == 2) || (gameObject3 != null && gameObject3.GetComponent<PitchforkWeaponScript>().subType == 2);
		int num = 0;
		switch (weaponLevel)
		{
		case 1:
			if (!flag10 && !flag11)
			{
				num = Random.Range(0, 2);
			}
			else if (flag10)
			{
				num = 1;
			}
			else if (flag11)
			{
				num = 0;
			}
			break;
		case 2:
			num = Random.Range(0, 3);
			if (flag10 && num == 0)
			{
				num = (flag12 ? 1 : 2);
			}
			else if (flag11 && num == 1)
			{
				num = ((!flag12) ? 2 : 0);
			}
			else if (flag12 && num == 2)
			{
				num = ((!flag11) ? 1 : 0);
			}
			break;
		}
		if (iTouchType == TouchType.OnBegan && gameObject != null && flag && !flag4 && !flag5 && !flag6 && gameObject.GetComponent<PitchforkWeaponScript>().isClickOnFork(iTouchEndedPosition))
		{
			gameObject.GetComponent<PitchforkWeaponScript>().WeaponAction(iTouchEndedPosition, iTouchType);
		}
		else if (iTouchType == TouchType.OnBegan && gameObject2 != null && flag2 && !flag4 && !flag5 && !flag6 && gameObject2.GetComponent<PitchforkWeaponScript>().isClickOnFork(iTouchEndedPosition))
		{
			gameObject2.GetComponent<PitchforkWeaponScript>().WeaponAction(iTouchEndedPosition, iTouchType);
		}
		else if (iTouchType == TouchType.OnBegan && gameObject3 != null && flag3 && !flag4 && !flag5 && !flag6 && gameObject3.GetComponent<PitchforkWeaponScript>().isClickOnFork(iTouchEndedPosition))
		{
			gameObject3.GetComponent<PitchforkWeaponScript>().WeaponAction(iTouchEndedPosition, iTouchType);
		}
		else if (gameObject == null && !flag6 && !flag5 && !flag8 && !flag9)
		{
			gameObject4 = CreateWeapon(iWeapon, Resources.Load("Prefabs/Weapon Prefabs/Pitchfork" + num + "Prefab") as GameObject, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			gameObject4.GetComponent<PitchforkWeaponScript>().subType = num;
		}
		else if (gameObject != null && (!flag || flag4) && !flag5 && !flag6 && !flag8 && !flag9)
		{
			if (!isDragging)
			{
				gameObject.GetComponent<PitchforkWeaponScript>().WeaponAction(iTouchEndedPosition, iTouchType);
			}
		}
		else if (gameObject2 == null && weaponLevel >= 1 && !flag6 && !flag5 && !flag7 && !flag9)
		{
			gameObject4 = CreateWeapon(iWeapon, Resources.Load("Prefabs/Weapon Prefabs/Pitchfork" + num + "Prefab") as GameObject, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			gameObject4.GetComponent<PitchforkWeaponScript>().subType = num;
		}
		else if (gameObject2 != null && (!flag2 || flag5) && !flag4 && !flag6 && !flag7 && !flag9)
		{
			if (!isDragging)
			{
				gameObject2.GetComponent<PitchforkWeaponScript>().WeaponAction(iTouchEndedPosition, iTouchType);
			}
		}
		else if (gameObject3 == null && weaponLevel >= 2 && !flag4 && !flag5 && !flag7 && !flag8)
		{
			gameObject4 = CreateWeapon(iWeapon, Resources.Load("Prefabs/Weapon Prefabs/Pitchfork" + num + "Prefab") as GameObject, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			gameObject4.GetComponent<PitchforkWeaponScript>().subType = num;
		}
		else if (gameObject3 != null && (!flag3 || flag6) && !flag4 && !flag5 && !flag7 && !flag8 && !isDragging)
		{
			gameObject3.GetComponent<PitchforkWeaponScript>().WeaponAction(iTouchEndedPosition, iTouchType);
		}
		return gameObject4;
	}

	private GameObject CreateLandmineWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		return CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
	}

	private GameObject CreatePopWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		if (touchStartedWithDrag)
		{
			return null;
		}
		GameObject result = null;
		PopWeaponScript component = iWeaponPrefab.GetComponent<PopWeaponScript>();
		int num = GetWeaponLevel(iWeapon);
		if (num == -1)
		{
			num = component.currentLevel;
		}
		float num2 = component.COOL_DOWN_RAPID_CLICK[num];
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			swipeTimer = MAX_SWIPE_TIME;
			break;
		case TouchType.OnEnded:
		{
			float num3 = Vector3.Distance(iTouchBeganPosition, iTouchEndedPosition);
			if (num3 > MIN_DISTANCE_TO_AIM && swipeTimer > 0f)
			{
				result = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			}
			else if (coolDownTimer <= 0f)
			{
				coolDownTimer = num2;
				result = CreateWeapon(iWeapon, iWeaponPrefab, iTouchEndedPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			}
			break;
		}
		}
		return result;
	}

	private GameObject CreateCoinWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		if (touchStartedWithDrag)
		{
			return null;
		}
		GameObject result = null;
		FruitWeaponScript component = iWeaponPrefab.GetComponent<FruitWeaponScript>();
		int num = GetWeaponLevel(iWeapon);
		if (num == -1)
		{
			num = component.currentLevel;
		}
		float num2 = 0.15f;
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			swipeTimer = MAX_SWIPE_TIME;
			break;
		case TouchType.OnEnded:
		{
			float num3 = Vector3.Distance(iTouchBeganPosition, iTouchEndedPosition);
			if (num3 > MIN_DISTANCE_TO_AIM && swipeTimer > 0f)
			{
				for (int i = 0; i <= num; i++)
				{
					result = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
				}
			}
			else if (coolDownTimer <= 0f)
			{
				coolDownTimer = num2;
				for (int j = 0; j <= num; j++)
				{
					result = CreateWeapon(iWeapon, iWeaponPrefab, iTouchEndedPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
				}
			}
			break;
		}
		}
		return result;
	}

	private GameObject CreateDessertWeapon(WeaponType iWeapon, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		GameObject gameObject = null;
		gameObject = Random.Range(0, GetWeaponLevel(WeaponType.Cake) + 1) switch
		{
			0 => Resources.Load("Prefabs/Weapon Prefabs/PiePrefab") as GameObject, 
			1 => Resources.Load("Prefabs/Weapon Prefabs/cupcakePrefab") as GameObject, 
			_ => Resources.Load("Prefabs/Weapon Prefabs/CakePrefab") as GameObject, 
		};
		if (gameObject != null)
		{
			return CreateFruitWeapon(iWeapon, gameObject, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
		}
		return null;
	}

	private GameObject CreateValentineCrapWeapon(WeaponType iWeapon, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		GameObject gameObject = null;
		int num = (GetWeaponLevel(WeaponType.ValentineCrap) + 1) * 3;
		if (num > 7)
		{
			num = 7;
		}
		int num2 = Random.Range(0, num);
		switch (num2)
		{
		case 0:
		case 3:
		case 6:
		{
			float num3 = 0f;
			GameObject result = null;
			switch (num2)
			{
			case 0:
			{
				gameObject = Resources.Load("Prefabs/Weapon Prefabs/ValentineCrapMugPrefab") as GameObject;
				PlatesWeaponScript component2 = gameObject.GetComponent<PlatesWeaponScript>();
				int num5 = GetWeaponLevel(iWeapon);
				if (num5 == -1)
				{
					num5 = component2.currentLevel;
				}
				num3 = component2.COOL_DOWN_RAPID_CLICK[num5];
				break;
			}
			case 3:
			{
				gameObject = Resources.Load("Prefabs/Weapon Prefabs/ValentineCrapBearPrefab") as GameObject;
				ValentineCrapBearWeaponScript component3 = gameObject.GetComponent<ValentineCrapBearWeaponScript>();
				int num6 = GetWeaponLevel(iWeapon);
				if (num6 == -1)
				{
					num6 = component3.currentLevel;
				}
				num3 = component3.COOL_DOWN_RAPID_CLICK[num6];
				break;
			}
			case 6:
			{
				gameObject = Resources.Load("Prefabs/Weapon Prefabs/ValentineCrapBoxPrefab") as GameObject;
				ValentineCrapBoxWeaponScript component = gameObject.GetComponent<ValentineCrapBoxWeaponScript>();
				int num4 = GetWeaponLevel(iWeapon);
				if (num4 == -1)
				{
					num4 = component.currentLevel;
				}
				num3 = component.COOL_DOWN_RAPID_CLICK[num4];
				break;
			}
			}
			switch (iTouchType)
			{
			case TouchType.OnBegan:
				swipeTimer = MAX_SWIPE_TIME;
				break;
			case TouchType.OnEnded:
			{
				float num7 = Vector3.Distance(iTouchBeganPosition, iTouchEndedPosition);
				if (num7 > MIN_DISTANCE_TO_AIM && swipeTimer > 0f)
				{
					result = CreateWeapon(iWeapon, gameObject, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
				}
				else if (coolDownTimer <= 0f)
				{
					coolDownTimer = num3;
					result = CreateWeapon(iWeapon, gameObject, iTouchEndedPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
				}
				break;
			}
			}
			return result;
		}
		case 1:
		case 2:
			gameObject = Resources.Load("Prefabs/Weapon Prefabs/ValentineCrapChocolatePrefab") as GameObject;
			break;
		case 4:
		case 5:
			gameObject = Resources.Load("Prefabs/Weapon Prefabs/ValentineCrapHeartPrefab") as GameObject;
			break;
		}
		if (gameObject != null)
		{
			return CreateFruitWeapon(iWeapon, gameObject, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
		}
		return null;
	}

	private GameObject CreateFruitWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		if (touchStartedWithDrag)
		{
			return null;
		}
		GameObject result = null;
		FruitWeaponScript component = iWeaponPrefab.GetComponent<FruitWeaponScript>();
		int num = GetWeaponLevel(iWeapon);
		if (num == -1)
		{
			num = component.currentLevel;
		}
		float num2 = component.COOL_DOWN_RAPID_CLICK[num];
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			swipeTimer = MAX_SWIPE_TIME;
			break;
		case TouchType.OnEnded:
		{
			float num3 = Vector3.Distance(iTouchBeganPosition, iTouchEndedPosition);
			if (num3 > MIN_DISTANCE_TO_AIM && swipeTimer > 0f)
			{
				result = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			}
			else if (coolDownTimer <= 0f)
			{
				coolDownTimer = num2;
				result = CreateWeapon(iWeapon, iWeaponPrefab, iTouchEndedPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			}
			break;
		}
		}
		return result;
	}

	private GameObject CreateGrenadeWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		if (touchStartedWithDrag)
		{
			return null;
		}
		GameObject result = null;
		GrenadeWeaponScript component = iWeaponPrefab.GetComponent<GrenadeWeaponScript>();
		int num = GetWeaponLevel(iWeapon);
		if (num == -1)
		{
			num = component.currentLevel;
		}
		float num2 = component.COOL_DOWN_RAPID_CLICK[num];
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			swipeTimer = MAX_SWIPE_TIME;
			break;
		case TouchType.OnEnded:
		{
			float num3 = Vector3.Distance(iTouchBeganPosition, iTouchEndedPosition);
			if (num3 > MIN_DISTANCE_TO_AIM && swipeTimer > 0f)
			{
				result = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			}
			else if (coolDownTimer <= 0f)
			{
				coolDownTimer = num2;
				result = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			}
			break;
		}
		}
		return result;
	}

	private GameObject CreatePumpkinGrenadeWeapon(WeaponType iWeapon, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		if (touchStartedWithDrag)
		{
			return null;
		}
		GameObject result = null;
		int num = GetWeaponLevel(iWeapon);
		if (num == -1)
		{
			num = 0;
		}
		GameObject gameObject = null;
		gameObject = ((num < 2 || !(Random.value < 0.08f)) ? (Resources.Load("Prefabs/Weapon Prefabs/PumpkinGrenadePrefab") as GameObject) : (Resources.Load("Prefabs/Weapon Prefabs/PumpkinGrenade2Prefab") as GameObject));
		GrenadeWeaponScript component = gameObject.GetComponent<GrenadeWeaponScript>();
		float num2 = component.COOL_DOWN_RAPID_CLICK[num];
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			swipeTimer = MAX_SWIPE_TIME;
			break;
		case TouchType.OnEnded:
		{
			float num3 = Vector3.Distance(iTouchBeganPosition, iTouchEndedPosition);
			if (num3 > MIN_DISTANCE_TO_AIM && swipeTimer > 0f)
			{
				result = CreateWeapon(iWeapon, gameObject, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			}
			else if (coolDownTimer <= 0f)
			{
				coolDownTimer = num2;
				result = CreateWeapon(iWeapon, gameObject, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			}
			break;
		}
		}
		return result;
	}

	private GameObject CreateFlamingBottleWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		if (touchStartedWithDrag)
		{
			return null;
		}
		GameObject result = null;
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			swipeTimer = MAX_SWIPE_TIME;
			break;
		case TouchType.OnEnded:
		{
			float num = Vector3.Distance(iTouchBeganPosition, iTouchEndedPosition);
			if (num > MIN_DISTANCE_TO_AIM && swipeTimer > 0f)
			{
				CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			}
			else
			{
				CreateWeapon(iWeapon, iWeaponPrefab, iTouchEndedPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			}
			break;
		}
		}
		return result;
	}

	private GameObject CreatePlatesWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		if (touchStartedWithDrag)
		{
			return null;
		}
		GameObject result = null;
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			swipeTimer = MAX_SWIPE_TIME;
			break;
		case TouchType.OnEnded:
		{
			float num = Vector3.Distance(iTouchBeganPosition, iTouchEndedPosition);
			if (num > MIN_DISTANCE_TO_AIM && swipeTimer > 0f)
			{
				CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			}
			break;
		}
		}
		return result;
	}

	private GameObject CreateBatWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		if (touchStartedWithDrag)
		{
			return null;
		}
		StartCoroutine(CreateBatWeaponHelper(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType));
		return null;
	}

	private IEnumerator CreateBatWeaponHelper(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		int numBats = 3;
		for (int i = 0; i < numBats; i++)
		{
			float randomScale = Random.Range(0.4f, 1f);
			iTouchEndedPosition.x *= Random.value;
			iTouchEndedPosition.y *= Random.value;
			GameObject weapon = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			weapon.transform.localScale = new Vector3(randomScale, randomScale, randomScale);
			yield return new WaitForSeconds(0.5f);
		}
	}

	private GameObject CreateChalkWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		if (touchStartedWithDrag)
		{
			return null;
		}
		GameObject result = null;
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			swipeTimer = MAX_SWIPE_TIME;
			break;
		case TouchType.OnEnded:
		{
			float num = Vector3.Distance(iTouchBeganPosition, iTouchEndedPosition);
			if (num > MIN_DISTANCE_TO_AIM && swipeTimer > 0f)
			{
				result = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			}
			else if (coolDownTimer <= 0f)
			{
				result = CreateWeapon(iWeapon, iWeaponPrefab, iTouchEndedPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			}
			break;
		}
		}
		return result;
	}

	private GameObject CreatePhoneWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		if (touchStartedWithDrag)
		{
			return null;
		}
		GameObject gameObject = null;
		float num = 1.5f;
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			swipeTimer = num;
			break;
		case TouchType.OnEnded:
		{
			float num2 = Vector3.Distance(iTouchBeganPosition, iTouchEndedPosition);
			if (!(num2 > MIN_DISTANCE_TO_AIM) || !(swipeTimer < num))
			{
				break;
			}
			bool flag = false;
			bool flag2 = false;
			bool flag3 = false;
			foreach (GameObject allMeleeWeapon in allMeleeWeapons)
			{
				if (!(allMeleeWeapon == null) && allMeleeWeapon.GetComponent<WeaponScript>().weaponType == WeaponType.Phone)
				{
					if (allMeleeWeapon.GetComponent<MeleeWeaponScript>().subType == 0)
					{
						MonoBehaviour.print("phone1existed");
						flag = true;
					}
					else if (allMeleeWeapon.GetComponent<MeleeWeaponScript>().subType == 1)
					{
						flag2 = true;
					}
					else if (allMeleeWeapon.GetComponent<MeleeWeaponScript>().subType == 2)
					{
						flag3 = true;
					}
				}
			}
			MonoBehaviour.print("touch begain:" + iTouchBeganPosition);
			MonoBehaviour.print("touch ended:" + iTouchEndedPosition);
			int weaponLevel = GetWeaponLevel(iWeapon);
			if (!flag)
			{
				gameObject = CreateWeapon(iWeapon, Resources.Load("Prefabs/Weapon Prefabs/PhonePrefab") as GameObject, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
				gameObject.GetComponent<PhoneWeaponScript>().setSubType(0);
			}
			else if (!flag2 && weaponLevel >= 1)
			{
				gameObject = CreateWeapon(iWeapon, Resources.Load("Prefabs/Weapon Prefabs/PhonePrefab") as GameObject, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
				gameObject.GetComponent<PhoneWeaponScript>().setSubType(1);
			}
			else if (!flag3 && weaponLevel == 2)
			{
				gameObject = CreateWeapon(iWeapon, Resources.Load("Prefabs/Weapon Prefabs/PhonePrefab") as GameObject, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
				gameObject.GetComponent<PhoneWeaponScript>().setSubType(2);
			}
			break;
		}
		}
		return gameObject;
	}

	private GameObject CreateClubWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		bool flag = false;
		bool flag2 = false;
		bool flag3 = false;
		foreach (GameObject allMeleeWeapon in allMeleeWeapons)
		{
			if (!(allMeleeWeapon == null) && allMeleeWeapon.GetComponent<WeaponScript>().weaponType == WeaponType.Club)
			{
				if (allMeleeWeapon.GetComponent<MeleeWeaponScript>().subType == 0)
				{
					flag = true;
				}
				else if (allMeleeWeapon.GetComponent<MeleeWeaponScript>().subType == 1)
				{
					flag2 = true;
				}
				else if (allMeleeWeapon.GetComponent<MeleeWeaponScript>().subType == 2)
				{
					flag3 = true;
				}
			}
		}
		GameObject result = null;
		int weaponLevel = GetWeaponLevel(iWeapon);
		if (!flag)
		{
			result = CreateWeapon(iWeapon, Resources.Load("Prefabs/Weapon Prefabs/GolfClub0Prefab") as GameObject, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
		}
		else if (!flag2 && weaponLevel >= 1)
		{
			result = CreateWeapon(iWeapon, Resources.Load("Prefabs/Weapon Prefabs/GolfClub1Prefab") as GameObject, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
		}
		else if (!flag3 && weaponLevel == 2)
		{
			result = CreateWeapon(iWeapon, Resources.Load("Prefabs/Weapon Prefabs/GolfClub2Prefab") as GameObject, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
		}
		return result;
	}

	private GameObject CreateBowlingBallWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		bool flag = false;
		foreach (GameObject allMeleeWeapon in allMeleeWeapons)
		{
			if (allMeleeWeapon == null || allMeleeWeapon.GetComponent<WeaponScript>().weaponType != WeaponType.BowlingPin)
			{
				continue;
			}
			flag = true;
			break;
		}
		int num = 3;
		Vector2 centerPointOfScreen = GameController.instance.GetCenterPointOfScreen();
		Vector3 vector = new Vector3(centerPointOfScreen.x * 0.4f, centerPointOfScreen.y * 0.75f, 0f);
		if (iTouchEndedPosition.x < centerPointOfScreen.x)
		{
			vector.x += centerPointOfScreen.x;
		}
		GameObject gameObject2 = CreateMeleeWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
		BowlingBallWeaponScript component = gameObject2.GetComponent<BowlingBallWeaponScript>();
		Vector3 vector2 = new Vector3(0f, 0f, -1000f);
		if (!flag)
		{
			GameObject iWeaponPrefab2 = Resources.Load("Prefabs/Weapon Prefabs/BowlingPinPrefab") as GameObject;
			for (int i = 0; i < num; i++)
			{
				GameObject gameObject3 = CreateWeapon(WeaponType.BowlingPin, iWeaponPrefab2, vector2, vector2, iBodyPosition, iHeadPosition);
				gameObject3.name = "BowlingPin";
				WeaponScript component2 = gameObject3.GetComponent<WeaponScript>();
				component2.SetLevel(0);
				component.AddPin(gameObject3);
				StartCoroutine(component.PlaceNewPins(0f));
			}
		}
		return gameObject2;
	}

	private GameObject CreateFirecrackerWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		GameObject result = null;
		if (iTouchType == TouchType.OnEnded)
		{
			result = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
		}
		return result;
	}

	private GameObject CreateMarioPlantWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		return null;
	}

	private GameObject CreateEnergySwordWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType, bool isDragging)
	{
		GameObject gameObject = null;
		bool flag = false;
		foreach (GameObject allMeleeWeapon in allMeleeWeapons)
		{
			if (allMeleeWeapon == null || allMeleeWeapon.GetComponent<WeaponScript>().weaponType != iWeapon)
			{
				continue;
			}
			flag = true;
			gameObject = allMeleeWeapon;
			break;
		}
		if (iTouchType == TouchType.OnEnded)
		{
			if (flag)
			{
				gameObject.GetComponent<WeaponScript>().DestroyWeapon();
			}
		}
		else
		{
			if (!flag)
			{
				gameObject = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
			}
			if (!isDragging)
			{
				gameObject.GetComponent<SlashWeaponScript>().WeaponAction(iTouchEndedPosition, iTouchType);
			}
		}
		return gameObject;
	}

	private GameObject CreateHoveringMissileWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		GameObject result = null;
		if (iWeaponPrefab == null)
		{
			return null;
		}
		WeaponScript component = iWeaponPrefab.GetComponent<HoveringMissileWeaponScript>();
		HoveringMissileWeaponScript[] hoverMissiles = GetHoverMissiles();
		int weaponLevel = GetWeaponLevel(iWeapon);
		int num = hoverMissiles.Length;
		int num2 = component.maximumCount[weaponLevel];
		if (num < num2)
		{
			result = CreateArrowWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition, iTouchType);
		}
		else if (iTouchType == TouchType.OnBegan)
		{
			HoveringMissileWeaponScript[] array = hoverMissiles;
			foreach (HoveringMissileWeaponScript hoveringMissileWeaponScript in array)
			{
				hoveringMissileWeaponScript.LaunchHoveringMissile();
			}
		}
		return result;
	}

	private GameObject CreateGiantShurikenWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		GameObject gameObject = null;
		if (iWeaponPrefab == null)
		{
			return null;
		}
		GiantShurikenWeaponScript component = iWeaponPrefab.GetComponent<GiantShurikenWeaponScript>();
		GiantShurikenWeaponScript[] giantShurikens = GetGiantShurikens();
		int weaponLevel = GetWeaponLevel(iWeapon);
		int num = giantShurikens.Length;
		int num2 = component.maximumCount[weaponLevel];
		if (iTouchType == TouchType.OnEnded)
		{
			gameObject = CreateWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iHeadPosition, iBodyPosition);
		}
		if (gameObject != null)
		{
			GiantShurikenWeaponScript component2 = gameObject.GetComponent<GiantShurikenWeaponScript>();
			if (num == 0 || num == num2 || readyToAutoFireTimer <= 0f)
			{
				readyToAutoFireTimer = component2.COOL_DOWN_AUTO_FIRE[component2.currentLevel];
			}
			component2.COOL_DOWN_AUTO_FIRE[component2.currentLevel] = readyToAutoFireTimer;
		}
		return gameObject;
	}

	private GameObject CreateChargableFireBall(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		ChargableWeaponScript component = iWeaponPrefab.GetComponent<ChargableWeaponScript>();
		ChargableWeaponScript[] chargableWeapon = GetChargableWeapon();
		int num = chargableWeapon.Length;
		float num2 = Vector3.Distance(iTouchBeganPosition, iTouchEndedPosition);
		GameObject gameObject = null;
		if (iWeaponPrefab == null)
		{
			return null;
		}
		int num3 = GetWeaponLevel(iWeapon);
		if (num3 == -1)
		{
			num3 = component.currentLevel;
		}
		float num4 = component.chargeTime[num3];
		float num5 = component.COOL_DOWN_RAPID_CLICK[num3];
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			readyToAutoFireTimer = 0f;
			break;
		case TouchType.OnMoved:
		case TouchType.OnStationary:
		{
			if (readyToAutoFireTimer <= 0f)
			{
				readyToAutoFireTimer = num4;
			}
			else if (num < component.countPerLevel[num3] && num4 - readyToAutoFireTimer >= component.chargeTimeToNextLevel[num3] * (float)num + component.minChargeTime)
			{
				gameObject = CreateChargingWeapon(iWeapon, iWeaponPrefab, iTouchBeganPosition, iTouchEndedPosition, iBodyPosition, iHeadPosition);
				gameObject.GetComponent<ChargableWeaponScript>().chargeLevel = num;
				if (num > 0)
				{
					gameObject.GetComponent<ChargableWeaponScript>().firstAngle = chargableWeapon[0].Angle;
				}
			}
			ChargableWeaponScript[] array2 = chargableWeapon;
			foreach (ChargableWeaponScript chargableWeaponScript2 in array2)
			{
				chargableWeaponScript2.rotationPoint = GetWeaponPositionByClick(iTouchEndedPosition);
			}
			break;
		}
		case TouchType.OnEnded:
			if (num != 0 || !(coolDownTimer <= 0f) || (!(num2 > 75f) && num2 != 0f))
			{
				ChargableWeaponScript[] array = chargableWeapon;
				foreach (ChargableWeaponScript chargableWeaponScript in array)
				{
					chargableWeaponScript.LaunchFireBall();
				}
			}
			break;
		}
		return gameObject;
	}

	private GameObject CreateChargingWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBossHeadPosition, Vector3 iBossBodyPosition)
	{
		GameObject gameObject = null;
		float num = Vector3.Distance(iTouchBeganPosition, iTouchEndedPosition);
		Vector3 zero = Vector3.zero;
		float lAUNCH_WEAPON_FORCE = LAUNCH_WEAPON_FORCE;
		if (num > MIN_DISTANCE_TO_AIM)
		{
			zero = iTouchEndedPosition - iTouchBeganPosition;
			float num2 = swipeTimer / MAX_SWIPE_TIME;
			lAUNCH_WEAPON_FORCE = zero.magnitude + num2 * 50f;
		}
		Vector3 weaponPositionByClick = GetWeaponPositionByClick(iTouchEndedPosition);
		gameObject = CreateWeapon(iWeapon, iWeaponPrefab, weaponPositionByClick);
		WeaponScript component = gameObject.GetComponent<WeaponScript>();
		if (!component.weaponInFrontOfBoss)
		{
			Vector3 position = gameObject.transform.position;
			gameObject.transform.position = new Vector3(position.x, position.y, -0.48f);
		}
		return gameObject;
	}

	private GameObject CreateChargingWeapon(GameObject iWeaponPrefab, Vector3 iTouchBeganPosition)
	{
		if (currentLauncher != null)
		{
			UnityEngine.Object.Destroy(currentLauncher);
			currentLauncher = null;
		}
		Vector3 weaponPositionByClick = GetWeaponPositionByClick(iTouchBeganPosition);
		GameObject gameObject = UnityEngine.Object.Instantiate(iWeaponPrefab, weaponPositionByClick, Quaternion.identity) as GameObject;
		gameObject.name = iWeaponPrefab.name;
		return gameObject;
	}

	private GameObject CreateWeapon(WeaponType iWeapon, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBossHeadPosition, Vector3 iBossBodyPosition)
	{
		GameObject gameObject = null;
		float num = Vector3.Distance(iTouchBeganPosition, iTouchEndedPosition);
		Vector3 aimPosition = Vector3.zero;
		float force = LAUNCH_WEAPON_FORCE;
		if (num > MIN_DISTANCE_TO_AIM)
		{
			aimPosition = iTouchEndedPosition - iTouchBeganPosition;
			float num2 = swipeTimer / MAX_SWIPE_TIME;
			force = aimPosition.magnitude + num2 * 50f;
		}
		Vector3 weaponPositionByClick = GetWeaponPositionByClick(iTouchEndedPosition);
		gameObject = CreateWeapon(iWeapon, iWeaponPrefab, weaponPositionByClick);
		WeaponScript component = gameObject.GetComponent<WeaponScript>();
		if (!component.weaponInFrontOfBoss)
		{
			Vector3 position = gameObject.transform.position;
			gameObject.transform.position = new Vector3(position.x, position.y, -0.48f);
		}
		component.InitialLaunch(aimPosition, force);
		return gameObject;
	}

	private GameObject CreateWeapon(WeaponType iWeaponType, GameObject iWeaponPrefab, Vector3 iPosition)
	{
		GameObject gameObject = null;
		gameObject = UnityEngine.Object.Instantiate(iWeaponPrefab, iPosition, Quaternion.identity) as GameObject;
		WeaponScript component = gameObject.GetComponent<WeaponScript>();
		int num = GetWeaponLevel(iWeaponType);
		if (num == -1 && component != null)
		{
			num = component.currentLevel;
		}
		component.SetLevel(num);
		if (component.lastForever)
		{
			AddWeaponToMeleeArray(gameObject);
		}
		else if (component.timeToDestroy > MIN_TIME_FOR_PROJECTILE_ARRAY)
		{
			AddWeaponToProjectileArray(gameObject);
		}
		return gameObject;
	}

	private GameObject CreateLauncher(GameObject iLauncherPrefab, int iLevel, Vector3 iTouchBeganPosition, Vector3 iBodyPosition, Vector3 iHeadPosition)
	{
		if (iLauncherPrefab == null)
		{
			return null;
		}
		if (currentLauncher != null)
		{
			UnityEngine.Object.Destroy(currentLauncher);
			currentLauncher = null;
		}
		Vector3 weaponPositionByClick = GetWeaponPositionByClick(iTouchBeganPosition);
		GameObject gameObject = UnityEngine.Object.Instantiate(iLauncherPrefab, weaponPositionByClick, Quaternion.identity) as GameObject;
		gameObject.name = iLauncherPrefab.name;
		LauncherScript component = gameObject.GetComponent<LauncherScript>();
		component.CurrentLevel = iLevel;
		Vector3 vector = (iHeadPosition - iBodyPosition) * Random.value + iBodyPosition;
		Vector3 forward = GetWeaponPositionByClick(iTouchBeganPosition) - vector;
		Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		gameObject.transform.rotation = rotation;
		if (iBodyPosition.x < weaponPositionByClick.x)
		{
			Vector3 localScale = gameObject.transform.localScale;
			gameObject.transform.localScale = new Vector3(-1f * localScale.x, localScale.y, localScale.z);
		}
		return gameObject;
	}

	private GameObject CreateLauncherAndBulletWeapon(WeaponType iWeapon, GameObject iLauncherPrefab, GameObject iWeaponPrefab, Vector3 iTouchBeganPosition, Vector3 iTouchEndedPosition, Vector3 iBodyPosition, Vector3 iHeadPosition, TouchType iTouchType)
	{
		GameObject gameObject = null;
		ArrowWeaponScript component = iWeaponPrefab.GetComponent<ArrowWeaponScript>();
		int num = GetWeaponLevel(iWeapon);
		if (num == -1)
		{
			num = component.currentLevel;
		}
		float num2 = component.COOL_DOWN_RAPID_CLICK[num];
		float aUTO_FIRE_WAIT = component.AUTO_FIRE_WAIT;
		float num3 = component.COOL_DOWN_AUTO_FIRE[num];
		bool flag = false;
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			currentLauncher = CreateLauncher(iLauncherPrefab, num, iTouchBeganPosition, iBodyPosition, iHeadPosition);
			readyToAutoFireTimer = aUTO_FIRE_WAIT;
			break;
		case TouchType.OnMoved:
		case TouchType.OnStationary:
		{
			if (currentLauncher == null)
			{
				currentLauncher = CreateLauncher(iLauncherPrefab, num, iTouchBeganPosition, iBodyPosition, iHeadPosition);
				Debug.Log("No Launcher. Just create one");
				break;
			}
			Vector3 aimPosition = iTouchEndedPosition - iTouchBeganPosition;
			LauncherScript component2 = currentLauncher.GetComponent<LauncherScript>();
			component2.RotateLauncher(aimPosition);
			if (readyToAutoFireTimer <= 0f && coolDownTimer <= 0f && !component2.IsReloadingAmmo())
			{
				flag = true;
				coolDownTimer = num3;
			}
			break;
		}
		case TouchType.OnEnded:
			if (readyToAutoFireTimer <= 0f && coolDownTimer <= 0f)
			{
				flag = true;
				coolDownTimer = num2;
			}
			break;
		}
		if (flag && currentLauncher != null)
		{
			LauncherScript component3 = currentLauncher.GetComponent<LauncherScript>();
			if (iWeapon == WeaponType.Shotgun)
			{
				int num4 = (num + 1) * 3;
				for (int i = 0; i < num4; i++)
				{
					gameObject = CreateWeapon(iWeapon, iWeaponPrefab, iTouchEndedPosition, iTouchBeganPosition, iHeadPosition, iBodyPosition);
					gameObject.transform.parent = currentLauncher.transform;
					GunWeaponScript component4 = gameObject.GetComponent<GunWeaponScript>();
					component4.FireShotgunBullet(i, num4);
					component4.FireBulletAction();
					component3.FireLauncherAction();
					component3.DecrementAmmoAndReload();
				}
			}
			if (iWeapon == WeaponType.CandyCaneShotgun)
			{
				int num5 = (num + 1) * 3;
				for (int j = 0; j < num5; j++)
				{
					gameObject = CreateWeapon(iWeapon, iWeaponPrefab, iTouchEndedPosition, iTouchBeganPosition, iHeadPosition, iBodyPosition);
					gameObject.transform.parent = currentLauncher.transform;
					GunWeaponScript component5 = gameObject.GetComponent<GunWeaponScript>();
					component5.FireShotgunBullet(j, num5);
					component5.FireBulletAction();
					component3.FireLauncherAction();
					component3.DecrementAmmoAndReload();
				}
			}
			else
			{
				gameObject = CreateWeapon(iWeapon, iWeaponPrefab, iTouchEndedPosition, iTouchBeganPosition, iHeadPosition, iBodyPosition);
				gameObject.transform.parent = currentLauncher.transform;
				GunWeaponScript component6 = gameObject.GetComponent<GunWeaponScript>();
				component6.FireBullet();
				component6.FireBulletAction();
				component3.FireLauncherAction();
				component3.DecrementAmmoAndReload();
			}
			if (gameObject != null && currentLauncher != null)
			{
				GameObject gameObject2 = component3.PopBulletShell(currentLauncher.transform.position);
				if (gameObject2 != null)
				{
					GameObject gameObject3 = allBullets[currentBulletIndex];
					if (gameObject3 != null)
					{
						UnityEngine.Object.Destroy(allBullets[currentBulletIndex]);
					}
					allBullets[currentBulletIndex] = gameObject2;
					currentBulletIndex++;
					currentBulletIndex %= MAX_BULLET_COUNT;
				}
			}
		}
		if (currentLauncher != null && iTouchType == TouchType.OnEnded)
		{
			UnityEngine.Object.DestroyObject(currentLauncher);
			currentLauncher = null;
		}
		if (currentLauncher != null && iWeapon == WeaponType.HairDryer)
		{
			Office lastUsedOffice = GameController.instance.saveFile.lastUsedOffice;
			if (lastUsedOffice == Office.AmberModern)
			{
				currentLauncher.GetComponent<HairDryerLauncherScript>().ChangeSprite("hairDryer2");
			}
		}
		return gameObject;
	}

	private void CreateSmallRocks(Vector3 iPosition, int NUM_SHARDS)
	{
		for (int i = 0; i < NUM_SHARDS; i++)
		{
			GameObject gameObject = Resources.Load("Prefabs/Weapon Prefabs/SmallRockPrefab") as GameObject;
			if (gameObject != null)
			{
				Vector3 iPosition2 = iPosition;
				float num = 0.6f;
				iPosition2.x += (Random.value - 0.5f) * num;
				iPosition2.y += Random.value * num;
				iPosition2.z = -0.54f;
				GameObject gameObject2 = CreateWeapon(WeaponType.SmallRock, gameObject, iPosition2);
				if (gameObject2 != null)
				{
					gameObject2.rigidbody.AddExplosionForce(1000f * (Random.value * 0.5f + 0.5f), iPosition, 2.5f);
					float num2 = 180f;
					Vector3 zero = Vector3.zero;
					zero.z = Random.Range(0f - num2, num2);
					gameObject2.transform.eulerAngles = zero;
				}
			}
			else
			{
				Debug.LogError("Can't find rock prefab!");
			}
		}
	}

	private void CreateSmallShards(Vector3 iPosition, int NUM_SHARDS, int subType)
	{
		for (int i = 0; i < NUM_SHARDS; i++)
		{
			GameObject gameObject = Resources.Load("Prefabs/Weapon Prefabs/Shard" + Random.Range(1, 5) + "Prefab") as GameObject;
			if (gameObject != null)
			{
				Vector3 iPosition2 = iPosition;
				float num = 0.6f;
				iPosition2.x += (Random.value - 0.5f) * num;
				iPosition2.y += Random.value * num;
				iPosition2.z = -0.54f;
				GameObject gameObject2 = CreateWeapon(WeaponType.Shards, gameObject, iPosition2);
				if (gameObject2 != null)
				{
					gameObject2.rigidbody.AddExplosionForce(100f * (Random.value * 0.5f + 0.5f), iPosition, 2.5f);
					float num2 = 180f;
					Vector3 zero = Vector3.zero;
					zero.z = Random.Range(0f - num2, num2);
					gameObject2.transform.eulerAngles = zero;
					float num3 = (Random.value - 0.5f) * 0.25f;
					float num4 = (Random.value - 0.5f) * 0.25f;
					float num5 = (Random.value - 0.5f) * 0.25f;
					switch (subType)
					{
					case 1:
						gameObject2.GetComponent<ShardsWeaponScript>().setColor(new Vector4(0.36f + num3, 0.65f + num4, 0.37f + num5, 0.7f));
						break;
					case 2:
						gameObject2.GetComponent<ShardsWeaponScript>().setColor(new Vector4(0.75686276f + num3, 0.7019608f + num4, 0.101960786f + num5, 0.7f));
						break;
					default:
						gameObject2.GetComponent<ShardsWeaponScript>().setColor(new Vector4(1f - num3, 1f - num3, 1f - num3, 0.7f));
						break;
					}
				}
			}
			else
			{
				Debug.LogError("Can't find shard prefab!");
			}
		}
	}

	private void CreateWatermelonPieces(int subType, Vector3 iPosition)
	{
		string text = "WatermelonLeftHalfPrefab";
		if (subType == 2)
		{
			text = "WatermelonRightHalfPrefab";
		}
		GameObject gameObject = Resources.Load("Prefabs/Weapon Prefabs/" + text) as GameObject;
		if (gameObject != null)
		{
			Vector3 iPosition2 = iPosition;
			float num = 0.6f;
			iPosition2.x += (Random.value - 0.5f) * num;
			iPosition2.y += Random.value * num;
			iPosition2.z = -0.54f;
			CreateWeapon(WeaponType.WatermelonPiece, gameObject, iPosition2);
		}
		else
		{
			Debug.LogError("Can't find watermelon half piece prefab!");
		}
	}

	private void CreatePineapplePieces(int subType, Vector3 iPosition)
	{
		GameObject gameObject = Resources.Load("Prefabs/Weapon Prefabs/PineconePrefab") as GameObject;
		if (gameObject != null)
		{
			Vector3 iPosition2 = iPosition;
			float num = 0.6f;
			iPosition2.x += (Random.value - 0.5f) * num;
			iPosition2.y += Random.value * num;
			iPosition2.z = -0.54f;
			CreateWeapon(WeaponType.Pinecone, gameObject, iPosition2);
		}
		else
		{
			Debug.LogError("Can't find pineapple cone prefab!");
		}
		GameObject gameObject2 = Resources.Load("Prefabs/Weapon Prefabs/PineappleGrenadePrefab") as GameObject;
		if (gameObject2 != null)
		{
			CreateWeapon(WeaponType.Grenade, gameObject2, iPosition);
		}
		else
		{
			Debug.LogError("Can't find pineapple cone prefab!");
		}
	}

	private void CreateClubBall(int subType, Vector3 iPosition)
	{
		int numBalls = Random.Range(1, 4);
		StartCoroutine(CreateClubBallAndWait(subType, iPosition, numBalls));
	}

	private IEnumerator CreateClubBallAndWait(int subType, Vector3 iPosition, int numBalls)
	{
		float waitTime = 0.5f;
		float z = iPosition.z;
		GameObject clubBallPrefab;
		float force;
		if (subType == 0 || subType == 2)
		{
			clubBallPrefab = Resources.Load("Prefabs/Weapon Prefabs/golfBallPrefab") as GameObject;
			force = 170f;
		}
		else
		{
			clubBallPrefab = Resources.Load("Prefabs/Weapon Prefabs/baseballPrefab") as GameObject;
			force = 300f;
		}
		if (clubBallPrefab != null)
		{
			Vector3[] corners = new Vector3[4]
			{
				new Vector3(3.5f, -2.2f, z),
				new Vector3(3.5f, 2.2f, z),
				new Vector3(-3.5f, 2.1f, z),
				new Vector3(-3.5f, -2.1f, z)
			};
			Vector3[] middle = new Vector3[4]
			{
				new Vector3(0.3f, -2.3f, z),
				new Vector3(0.3f, 2.3f, z),
				new Vector3(0.1f, -3.7f, z),
				new Vector3(-0.1f, -3.7f, z)
			};
			int randCorner = Random.Range(0, corners.Length);
			for (int i = 0; i < numBalls; i++)
			{
				int randMiddle = Random.Range(0, middle.Length);
				Vector3 startPos = corners[randCorner];
				Vector3 endPos = middle[randMiddle];
				Vector3 aimPosition = endPos - startPos;
				GameObject clubBall = CreateWeapon(WeaponType.ClubBall, clubBallPrefab, startPos);
				clubBall.rigidbody.AddForce(aimPosition * force * clubBall.rigidbody.mass);
				yield return new WaitForSeconds(waitTime);
			}
		}
	}

	private void CreatePumpkinPieces(int subType, Vector3 iPosition)
	{
		string text = "GiantPumpkinTopHalfPrefab";
		if (subType == 2)
		{
			text = "GiantPumpkinBottomHalfPrefab";
		}
		GameObject gameObject = Resources.Load("Prefabs/Weapon Prefabs/" + text) as GameObject;
		if (gameObject != null)
		{
			Vector3 iPosition2 = iPosition;
			float num = 0.6f;
			iPosition2.x += (Random.value - 0.5f) * num;
			iPosition2.y += Random.value * num;
			iPosition2.z = -0.54f;
			CreateWeapon(WeaponType.PumpkinPiece, gameObject, iPosition2);
		}
		else
		{
			Debug.LogError("Can't find pumpkin half piece prefab!");
		}
	}

	private void _CreateWeapon(MessageCreateWeapon msg)
	{
		if (msg.weaponType == WeaponType.Shards)
		{
			CreateSmallShards(msg.position, msg.createCount, msg.subType);
		}
		else if (msg.weaponType == WeaponType.SmallRock)
		{
			CreateSmallRocks(msg.position, msg.createCount);
		}
		else if (msg.weaponType == WeaponType.WatermelonPiece)
		{
			CreateWatermelonPieces(msg.subType, msg.position);
		}
		else if (msg.weaponType == WeaponType.Pinecone)
		{
			CreatePineapplePieces(msg.subType, msg.position);
		}
		else if (msg.weaponType == WeaponType.ClubBall)
		{
			CreateClubBall(msg.subType, msg.position);
		}
		else if (msg.weaponType == WeaponType.PumpkinPiece)
		{
			CreatePumpkinPieces(msg.subType, msg.position);
		}
	}

	private void AddWeaponToMeleeArray(GameObject iWeaponGO)
	{
		allMeleeWeapons.Add(iWeaponGO);
	}

	private void AddWeaponToProjectileArray(GameObject iWeaponGO)
	{
		GameObject gameObject = allProjectiles[currentProjectileCount];
		if (gameObject != null)
		{
			allProjectiles[currentProjectileCount].GetComponent<WeaponScript>().DestroyWeapon();
		}
		allProjectiles[currentProjectileCount] = iWeaponGO;
		currentProjectileCount++;
		currentProjectileCount %= MAX_PROJECTILE_COUNT;
		WeaponScript component = iWeaponGO.GetComponent<WeaponScript>();
		if (component != null)
		{
			DeleteExtraWeapons(component.weaponType, iWeaponGO.GetComponent<WeaponScript>().GetMaximumCount());
		}
	}

	private void _AddWeaponToArray(MessageAddWeaponToArray msg)
	{
		if (msg.theArray == WeaponArray.Melee)
		{
			AddWeaponToMeleeArray(msg.weaponGameObject);
		}
		else if (msg.theArray == WeaponArray.Projectile)
		{
			AddWeaponToProjectileArray(msg.weaponGameObject);
		}
	}

	private void DeleteExtraWeapons(WeaponType iWeaponType, int maxCount)
	{
		if (maxCount <= 0)
		{
			return;
		}
		int num = 0;
		for (int num2 = MAX_PROJECTILE_COUNT; num2 > 0; num2--)
		{
			int num3 = (currentProjectileCount + num2) % MAX_PROJECTILE_COUNT;
			if (allProjectiles[num3] != null)
			{
				WeaponScript component = allProjectiles[num3].GetComponent<WeaponScript>();
				if (component != null && component.weaponType == iWeaponType)
				{
					if (num >= maxCount)
					{
						component.DestroyWeapon();
					}
					else
					{
						num++;
					}
				}
			}
		}
	}

	private GameObject GetPreviousPostIt(bool isGluedOnObject)
	{
		for (int num = MAX_PROJECTILE_COUNT; num > 0; num--)
		{
			int num2 = (currentProjectileCount + num) % MAX_PROJECTILE_COUNT;
			if (allProjectiles[num2] != null && num2 + 1 != currentProjectileCount)
			{
				PostItWeaponScript component = allProjectiles[num2].GetComponent<PostItWeaponScript>();
				if (component != null && component.weaponType == WeaponType.PostIt && ((isGluedOnObject && component.IsGluedOnObject()) || (!isGluedOnObject && !component.IsGluedOnObject())))
				{
					return allProjectiles[num2];
				}
			}
		}
		return null;
	}

	private ChargableWeaponScript[] GetChargableWeapon()
	{
		List<ChargableWeaponScript> list = new List<ChargableWeaponScript>();
		for (int i = 0; i < allProjectiles.Length; i++)
		{
			GameObject gameObject = allProjectiles[i];
			if (!(gameObject == null))
			{
				ChargableWeaponScript component = gameObject.GetComponent<ChargableWeaponScript>();
				if (component != null && !component.isLaunched)
				{
					list.Add(component);
				}
			}
		}
		return list.ToArray();
	}

	private int GetWeaponLevel(WeaponType iWeaponType)
	{
		return GameController.instance.GetWeaponLevel(iWeaponType);
	}

	private GameObject GetWeaponPrefab(WeaponType iWeapon)
	{
		return GetWeaponPrefab(iWeapon, isLevelBased: false);
	}

	private GameObject GetWeaponPrefab(WeaponType iWeapon, bool isLevelBased)
	{
		string text = Enum.GetName(typeof(WeaponType), iWeapon);
		GameObject gameObject = null;
		if (isLevelBased)
		{
			int weaponLevel = GetWeaponLevel(iWeapon);
			return Resources.Load("Prefabs/Weapon Prefabs/" + text + weaponLevel + "Prefab") as GameObject;
		}
		return Resources.Load("Prefabs/Weapon Prefabs/" + text + "Prefab") as GameObject;
	}

	private GameObject GetWeaponPrefab(WeaponType iWeapon, int iLevel)
	{
		string text = Enum.GetName(typeof(WeaponType), iWeapon);
		return Resources.Load("Prefabs/Weapon Prefabs/" + text + iLevel + "Prefab") as GameObject;
	}

	private GameObject GetWeaponPrefab(string prefabName)
	{
		return Resources.Load("Prefabs/Weapon Prefabs/" + prefabName) as GameObject;
	}

	private GameObject GetLauncherPrefab(WeaponType iWeapon)
	{
		string text = Enum.GetName(typeof(WeaponType), iWeapon);
		return Resources.Load("Prefabs/Weapon Prefabs/" + text + "LauncherPrefab") as GameObject;
	}

	private GameObject GetLauncherPrefab(WeaponType iWeapon, int iLevel)
	{
		string text = Enum.GetName(typeof(WeaponType), iWeapon);
		return Resources.Load("Prefabs/Weapon Prefabs/" + text + iLevel + "LauncherPrefab") as GameObject;
	}

	private GiantShurikenWeaponScript[] GetGiantShurikens()
	{
		List<GiantShurikenWeaponScript> list = new List<GiantShurikenWeaponScript>();
		for (int i = 0; i < allProjectiles.Length; i++)
		{
			GameObject gameObject = allProjectiles[i];
			if (!(gameObject == null))
			{
				GiantShurikenWeaponScript component = gameObject.GetComponent<GiantShurikenWeaponScript>();
				if (component != null)
				{
					list.Add(component);
				}
			}
		}
		return list.ToArray();
	}

	private HoveringMissileWeaponScript[] GetHoverMissiles()
	{
		List<HoveringMissileWeaponScript> list = new List<HoveringMissileWeaponScript>();
		for (int i = 0; i < allProjectiles.Length; i++)
		{
			GameObject gameObject = allProjectiles[i];
			if (!(gameObject == null))
			{
				HoveringMissileWeaponScript component = gameObject.GetComponent<HoveringMissileWeaponScript>();
				if (component != null)
				{
					list.Add(component);
				}
			}
		}
		return list.ToArray();
	}

	private void Start()
	{
		allBullets = new GameObject[MAX_BULLET_COUNT];
		allProjectiles = new GameObject[MAX_PROJECTILE_COUNT];
		allMeleeWeapons = new ArrayList();
		sceneCamera = Camera.main;
		MessageController.instance.Listen("MSG_CREATE_WEAPON", this);
		MessageController.instance.Listen("MSG_ADD_WEAPON_ARRAY", this);
	}

	private void Update()
	{
		if (coolDownTimer > 0f)
		{
			coolDownTimer -= Time.deltaTime;
		}
		if (readyToAutoFireTimer > 0f)
		{
			readyToAutoFireTimer -= Time.deltaTime;
		}
		if (swipeTimer > 0f)
		{
			swipeTimer -= Time.deltaTime;
		}
	}

	private void FixedUpdate()
	{
	}

	public void destroyAllWeapons()
	{
		for (int num = allMeleeWeapons.Count - 1; num >= 0; num--)
		{
			GameObject gameObject = allMeleeWeapons[num] as GameObject;
			if (gameObject != null)
			{
				WeaponScript component = gameObject.GetComponent<WeaponScript>();
				if (component != null)
				{
					component.DestroyWeapon();
				}
				allMeleeWeapons.RemoveAt(num);
			}
		}
		for (int i = 0; i < MAX_PROJECTILE_COUNT; i++)
		{
			if (allProjectiles[i] != null)
			{
				WeaponScript component2 = allProjectiles[i].GetComponent<WeaponScript>();
				if (component2 != null)
				{
					component2.DestroyWeapon();
				}
			}
		}
		for (int j = 0; j < allBullets.Length; j++)
		{
			if (allBullets[j] != null)
			{
				UnityEngine.Object.Destroy(allBullets[j]);
			}
		}
	}

	public static Vector3 GetWorldPos(Vector2 screenPos)
	{
		Ray ray = Camera.main.ScreenPointToRay(screenPos);
		float distance = (0f - ray.origin.z) / ray.direction.z;
		return ray.GetPoint(distance);
	}

	private Vector3 GetWeaponPositionByClick(Vector3 iClickPosition)
	{
		Vector3 result = sceneCamera.ScreenToWorldPoint(new Vector3(iClickPosition.x, iClickPosition.y, 0f));
		result.z = -0.54f;
		return result;
	}

	private bool CurrentWeaponCountExistsLimit(WeaponType iWeaponType)
	{
		int num = 0;
		int num2 = 0;
		bool flag = false;
		for (int i = 0; i < MAX_PROJECTILE_COUNT; i++)
		{
			if (!(allProjectiles[i] != null))
			{
				continue;
			}
			WeaponScript component = allProjectiles[i].GetComponent<WeaponScript>();
			if (!(component != null) || component.weaponType != iWeaponType)
			{
				continue;
			}
			num++;
			if (!flag)
			{
				if (!component.maxCountPreventsCreation)
				{
					return false;
				}
				num2 = component.GetMaximumCount();
				flag = true;
			}
			if (num >= num2)
			{
				return true;
			}
		}
		return false;
	}
}
