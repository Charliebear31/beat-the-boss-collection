using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HUD : MonoBehaviour
{
	public const string HUD_WEAPON_NAME = "weaponName";

	public const string HUD_IS_WEAPON_MOST_RECENT = "isWeaponInMostRecent";

	public const string HUD_INDEX_IN_MOST_RECENT_LIST = "indexInMostRecentList";

	public const string HUD_IS_WEAPON_FAV = "isWeaponInFav";

	public const string HUD_WEAPON_COLOR = "weaponColor";

	public const string HUD_WEAPON_TEXT_NAME = "name";

	public const string HUD_WEAPON_TEXT_COST = "cost";

	public const string HUD_WEAPON_COIN_ICON = "coin";

	public const string HUD_WEAPON_ICON = "icon";

	public const string HUD_WEAPON_DIAMOND_ICON = "diamondIcon";

	public const string HUD_WEAPON_UPGRADE_ICON = "upgradeIcon";

	public const string HUD_WEAPON_LOCK_ICON = "LockIcon";

	private const float LOGO_BUTTON_HOLD_TIME = 3f;

	private const string NEW_ICON_NAME = "NewIcon";

	private const string SALE_ICON_NAME = "SaleIcon";

	private const int CATEGORY_SELECTED = 1;

	private const int CATEGORY_UNSELECTED = 0;

	private StoreItem currentSelectedWeaponPack = StoreItem.Coin1;

	private Camera HUDCamera;

	public Transform HUDWallTransform;

	public Transform MainMenuTransform;

	private UIButton mainMenuButton;

	private UIButton closeMenuButton;

	private UIButton fakeButton;

	private UIButton fakeButton2;

	private UIPanel mainMenuPanel;

	private UIPanel weaponsMenuPanel;

	private UIPanel storeMenuPanel;

	private UIPanel optionsMenuPanel;

	private UIStateToggleBtn weaponsMenuButton;

	private UIStateToggleBtn storeMenuButton;

	private UIStateToggleBtn optionsMenuButton;

	private UIPanel bubblePanel;

	private SpriteText bubbleText;

	private SpriteText reviveAmount;

	private UIButton previousWeaponButton;

	private GameObject coinIcon;

	private SpriteText coinText;

	private SpriteText diamondText;

	private Dictionary<WeaponCategory, UIScrollList> weaponList;

	private UIStateToggleBtn categoryOfficeButton;

	private UIStateToggleBtn categoryGunButton;

	private UIStateToggleBtn categoryKnifeButton;

	private UIStateToggleBtn categoryFoodButton;

	private UIStateToggleBtn categoryMiscButton;

	private UIScrollList favWeaponList;

	private GameObject favWeaponGroup;

	private float favWeaponTimer;

	private UIButton favWeaponHeld;

	private bool isHolding;

	private bool isFavOpened;

	private UIScrollList objectiveTextPanelList;

	private UIPanel objectivePanel;

	private SpriteText[] objDescriptions;

	private UIStateToggleBtn[] objCheckBoxes;

	private UIScrollList optionList;

	private UIStateToggleBtn optionSoundOnOffButton;

	private UIStateToggleBtn optionBossVoiceOnOffButton;

	private UIStateToggleBtn optionMsgOnOffButton;

	private UIStateToggleBtn optionPreviousWeaponOnOffButton;

	private UIButton optionLanguageButton;

	private UIButton optionLogoButton;

	private float logoButtonHoldTimer;

	private bool logoButtonIsHolding;

	private bool logoButtonIsShowGHID;

	private Dictionary<StoreCategory, UIScrollList> storeList;

	private UIStateToggleBtn categoryStoreBossButton;

	private UIStateToggleBtn categoryStoreCoinButton;

	private UIStateToggleBtn categoryStoreOfficeButton;

	private GameObject storeItemRevive;

	private GameObject saleCounterGO;

	private SpriteText saleCountDown;

	private GameObject languagePanel;

	private UIButton[] languageButtons;

	private tk2dSprite languageFakeButton;

	private GameObject prefabHeartIcon;

	private GameObject prefabUpgradeIcon;

	private GameObject prefabYellowStar;

	private GameObject prefabBlackStar;

	private GameObject prefabObjDescription;

	private GameObject prefabObjCheckBox;

	private GameObject prefabWeaponFakeButton;

	private GameObject prefabWeaponTextCost;

	private GameObject prefabWeaponTextName;

	private GameObject prefabCoinIcon;

	private GameObject prefabDiamondIcon;

	private GameObject prefabLockIcon;

	private GameObject prefabFavBlankButtonBg;

	private GameObject prefabLanguagePanel;

	private GameObject prefabDimScreen;

	private GameObject prefabNewIcon;

	private GameObject prefabSaleIcon;

	private GameObject prefabExclamationIcon;

	private GameObject blackStrip;

	private Vector3 FAV_BAR_LEFT = new Vector3(-3.5f, 0f, 0f);

	private Vector3 FAV_BAR_RIGHT = new Vector3(3.7f, 0f, 0f);

	private Vector3 FAV_BAR_OFF_SCREEN = new Vector3(5f, 0f, 0f);

	private Vector3 COIN_AMOUNT_MENU_OPENED = new Vector3(-0.3f, 2.3f, 1f);

	private Vector3 COIN_AMOUNT_MENU_CLOSED = new Vector3(3f, 2.3f, 1f);

	private Vector3 DIAMOND_AMOUNT_MENU_OPENED = new Vector3(-0.3f, 1.67f, 1f);

	private Vector3 DIAMOND_AMOUNT_MENU_CLOSED = new Vector3(8f, 1.67f, 1f);

	private Vector3 DIAMOND_AMOUNT_MENU_CLOSED_SHOW = new Vector3(3f, 1.67f, 1f);

	private Vector3 HEART_AMOUNT_MENU_OPENED = new Vector3(-2.749386f, 2.2f, -1f);

	private Vector3 HEART_AMOUNT_MENU_CLOSED = new Vector3(-6f, 2.2f, -1f);

	private Vector3 SALE_COUNTER_OPENED = new Vector3(-0.03f, -2.427f, -1.9f);

	private Vector3 SALE_COUNTER_CLOSED = new Vector3(-0.03f, -4f, -1.9f);

	private Vector3 PREVIOUS_WEAPON_BUTTON_ON = new Vector3(-3.51f, 2.277f, -1f);

	private Vector3 PREVIOUS_WEAPON_BUTTON_ON_MENU_OPENED = new Vector3(-3.51f, 1.65f, -1f);

	private Vector3 ZERO_VECTOR = new Vector3(0f, 0f, 0f);

	private Vector3 OFF_SCREEN_VECTOR = new Vector3(500f, 0f, 0f);

	private Vector3 WEAPON_LIST_POSITION;

	private Vector3 CLOSE_MENU_BUTTON_POSITION = new Vector3(-1.7f, 0.023f, 0f);

	private Color COLOR_DIM = new Color(0.1f, 0.1f, 0.1f, 0.8f);

	private GameObject[] weapons;

	private SpriteText[] weaponNames;

	private GameObject[] storeItems;

	private SpriteText[] storeItemDisplayNames;

	private SpriteText[] storeItemDescriptions;

	private HUDMode mode;

	private bool isHUDSalesGUIOn;

	private bool isHUDDiamondItemsOn;

	private int notEnoughCoinCount;

	private bool isOfficeJerkAdded;

	public bool isMenuOpened { get; private set; }

	private void Awake()
	{
		GameObject gameObject = GameObject.Find("HUD Camera_IPHONE");
		if (gameObject == null)
		{
			gameObject = GameObject.Find("HUD Camera_IPAD");
		}
		HUDCamera = gameObject.GetComponent<Camera>();
		GameObject gameObject2 = GameObject.Find("HUD_IPHONE");
		string text = "HUD_IPHONE/";
		if (gameObject2 == null)
		{
			text = "HUD_IPAD/";
		}
		favWeaponGroup = GameObject.Find("FavWeapon Group");
		favWeaponList = GameObject.Find("FavWeapon Scroll List").GetComponent<UIScrollList>();
		GameObject.Find(text + "Close Menu Button").GetComponent<UIButton>();
		closeMenuButton = GameObject.Find(text + "Close Menu Button").GetComponent<UIButton>();
		mainMenuPanel = GameObject.Find("0 Main Menu").GetComponent<UIPanel>();
		weaponsMenuPanel = GameObject.Find("1 Weapons Menu").GetComponent<UIPanel>();
		storeMenuPanel = GameObject.Find("2 Store Menu").GetComponent<UIPanel>();
		optionsMenuPanel = GameObject.Find("3 Options Menu").GetComponent<UIPanel>();
		fakeButton = GameObject.Find(text + "Menu System/0 Main Menu/Background/Fake Button").GetComponent<UIButton>();
		fakeButton2 = GameObject.Find(text + "Menu System/0 Main Menu/Background/Fake Button2").GetComponent<UIButton>();
		bubblePanel = GameObject.Find(text + "Menu System/Panel Text Bubble").GetComponent<UIPanel>();
		bubbleText = GameObject.Find(text + "Menu System/Panel Text Bubble/BubbleText").GetComponent<SpriteText>();
		objectivePanel = GameObject.Find(text + "Menu System/0 Main Menu/1 Weapons Menu/ObjectivePanel").GetComponent<UIPanel>();
		objectiveTextPanelList = GameObject.Find(text + "Menu System/0 Main Menu/1 Weapons Menu/ObjectivePanel/TextPanel ScrollList").GetComponent<UIScrollList>();
		mainMenuButton = GameObject.Find(text + "Menu System/0 Main Menu/Main Menu").GetComponent<UIButton>();
		weaponsMenuButton = GameObject.Find(text + "Menu System/0 Main Menu/Weapon").GetComponent<UIStateToggleBtn>();
		storeMenuButton = GameObject.Find(text + "Menu System/0 Main Menu/Store").GetComponent<UIStateToggleBtn>();
		coinText = GameObject.FindGameObjectWithTag("Cash Amount").GetComponent<SpriteText>();
		coinIcon = coinText.transform.FindChild("CoinIcon").gameObject;
		diamondText = GameObject.Find(text + "Diamond Amount").GetComponent<SpriteText>();
		optionsMenuButton = GameObject.Find(text + "Menu System/0 Main Menu/Options").GetComponent<UIStateToggleBtn>();
		optionList = GameObject.Find(text + "Menu System/0 Main Menu/3 Options Menu/Option List").GetComponent<UIScrollList>();
		optionSoundOnOffButton = GameObject.Find(text + "Menu System/0 Main Menu/3 Options Menu/ListContainer1/sound ON OFF").GetComponent<UIStateToggleBtn>();
		optionBossVoiceOnOffButton = GameObject.Find(text + "Menu System/0 Main Menu/3 Options Menu/ListContainer1/boss voice ON OFF").GetComponent<UIStateToggleBtn>();
		optionLanguageButton = GameObject.Find(text + "Menu System/0 Main Menu/3 Options Menu/ListContainer2/Language").GetComponent<UIButton>();
		optionMsgOnOffButton = GameObject.Find(text + "Menu System/0 Main Menu/3 Options Menu/ListContainer2/msg ON OFF").GetComponent<UIStateToggleBtn>();
		optionPreviousWeaponOnOffButton = GameObject.Find(text + "Menu System/0 Main Menu/3 Options Menu/ListContainer2/PrevWeapon ON OFF").GetComponent<UIStateToggleBtn>();
		optionLogoButton = GameObject.Find(text + "Menu System/0 Main Menu/3 Options Menu/ListContainer2/Logo").GetComponent<UIButton>();
		optionLogoButton.SetInputDelegate(LogoButtonDelegate);
		categoryOfficeButton = GameObject.Find(text + "Menu System/0 Main Menu/1 Weapons Menu/CategoryOffice").GetComponent<UIStateToggleBtn>();
		categoryGunButton = GameObject.Find(text + "Menu System/0 Main Menu/1 Weapons Menu/CategoryGun").GetComponent<UIStateToggleBtn>();
		categoryKnifeButton = GameObject.Find(text + "Menu System/0 Main Menu/1 Weapons Menu/CategoryKnife").GetComponent<UIStateToggleBtn>();
		categoryFoodButton = GameObject.Find(text + "Menu System/0 Main Menu/1 Weapons Menu/CategoryFood").GetComponent<UIStateToggleBtn>();
		categoryMiscButton = GameObject.Find(text + "Menu System/0 Main Menu/1 Weapons Menu/CategoryMisc").GetComponent<UIStateToggleBtn>();
		weaponList = new Dictionary<WeaponCategory, UIScrollList>(GHConst.WEAPON_CATEGORY_COUNT);
		weaponList.Add(WeaponCategory.Office, GameObject.Find("WeaponListOffice").GetComponent<UIScrollList>());
		weaponList.Add(WeaponCategory.Knife, GameObject.Find("WeaponListKnife").GetComponent<UIScrollList>());
		weaponList.Add(WeaponCategory.Gun, GameObject.Find("WeaponListGun").GetComponent<UIScrollList>());
		weaponList.Add(WeaponCategory.Food, GameObject.Find("WeaponListFood").GetComponent<UIScrollList>());
		weaponList.Add(WeaponCategory.Misc, GameObject.Find("WeaponListMisc").GetComponent<UIScrollList>());
		categoryStoreBossButton = GameObject.Find(text + "Menu System/0 Main Menu/2 Store Menu/CategoryBoss").GetComponent<UIStateToggleBtn>();
		categoryStoreCoinButton = GameObject.Find(text + "Menu System/0 Main Menu/2 Store Menu/CategoryCoin").GetComponent<UIStateToggleBtn>();
		categoryStoreOfficeButton = GameObject.Find(text + "Menu System/0 Main Menu/2 Store Menu/CategoryOffice").GetComponent<UIStateToggleBtn>();
		UIScrollList component = GameObject.Find(text + "Menu System/0 Main Menu/2 Store Menu/StoreListBoss").GetComponent<UIScrollList>();
		UIScrollList component2 = GameObject.Find(text + "Menu System/0 Main Menu/2 Store Menu/StoreListCoin").GetComponent<UIScrollList>();
		UIScrollList component3 = GameObject.Find(text + "Menu System/0 Main Menu/2 Store Menu/StoreListOffice").GetComponent<UIScrollList>();
		storeList = new Dictionary<StoreCategory, UIScrollList>(GHConst.STORE_CATEGORY_COUNT);
		storeList.Add(StoreCategory.Boss, component);
		storeList.Add(StoreCategory.Coin, component2);
		storeList.Add(StoreCategory.Office, component3);
		reviveAmount = GameObject.Find(text + "ReviveAmount").GetComponent<SpriteText>();
		previousWeaponButton = GameObject.Find(text + "PreviousWeapon Button").GetComponent<UIButton>();
		saleCounterGO = GameObject.Find(text + "Menu System/0 Main Menu/Background/SaleCounter");
		saleCountDown = GameObject.Find(text + "Menu System/0 Main Menu/Background/SaleCounter/SaleCountDown").GetComponent<SpriteText>();
		prefabHeartIcon = Resources.Load("Prefabs/HUD/HeartIcon") as GameObject;
		prefabUpgradeIcon = Resources.Load("Prefabs/HUD/UpgradeIcon") as GameObject;
		prefabYellowStar = Resources.Load("Prefabs/HUD/YellowStar") as GameObject;
		prefabBlackStar = Resources.Load("Prefabs/HUD/BlackStar") as GameObject;
		prefabObjDescription = Resources.Load("Prefabs/HUD/ObjDescription") as GameObject;
		prefabObjCheckBox = Resources.Load("Prefabs/HUD/ObjCheckBox") as GameObject;
		prefabWeaponFakeButton = Resources.Load("Prefabs/HUD/WeaponFakeButton") as GameObject;
		prefabWeaponTextCost = Resources.Load("Prefabs/HUD/WeaponTextCost") as GameObject;
		prefabWeaponTextName = Resources.Load("Prefabs/HUD/WeaponTextName") as GameObject;
		prefabCoinIcon = Resources.Load("Prefabs/HUD/CoinIcon") as GameObject;
		prefabDiamondIcon = Resources.Load("Prefabs/HUD/DiamondIcon") as GameObject;
		prefabLockIcon = Resources.Load("Prefabs/HUD/LockIcon") as GameObject;
		prefabFavBlankButtonBg = Resources.Load("Prefabs/HUD/FavBlankButtonBg") as GameObject;
		prefabNewIcon = Resources.Load("Prefabs/HUD/NewIcon") as GameObject;
		prefabSaleIcon = Resources.Load("Prefabs/HUD/SaleIcon") as GameObject;
		prefabExclamationIcon = Resources.Load("Prefabs/HUD/ExclamationIcon") as GameObject;
		prefabLanguagePanel = Resources.Load("Prefabs/MISC/LanguagePanelPrefab") as GameObject;
		prefabDimScreen = Resources.Load("Prefabs/MISC/DimScreenPrefab") as GameObject;
	}

	private void Start()
	{
		IABAndroid.init(string.Empty);
		GameController instance = GameController.instance;
		MessageController.instance.Listen("MSG_ADD_CASH", this);
		MessageController.instance.Listen("MSG_ADD_HEART", this);
		MessageController.instance.Listen("MSG_ADD_DIAMOND", this);
		MessageController.instance.Listen("MSG_UNLOCK_OBJ", this);
		MessageController.instance.Listen("MSG_INSERT_STORE_ITEM", this);
		MessageController.instance.Listen("MSG_REFRESH_STORE", this);
		MessageController.instance.Listen("MSG_BRING_IN_REVIVE_BUTTON", this);
		MessageController.instance.Listen("MSG_HUD_TOUCH", this);
		MessageController.instance.Listen("MSG_ADD_DIM_SCREEN", this);
		MessageController.instance.Listen("MSG_UNLOCK_WEAPON", this);
		MessageController.instance.Listen("MSG_SHOW_WEAPON_PACK", this);
		if (instance.deviceType == DeviceType.iPad)
		{
			HEART_AMOUNT_MENU_OPENED = new Vector3(-3f, 2.5f, -1f);
			HEART_AMOUNT_MENU_CLOSED = new Vector3(-6f, 2.5f, -1f);
			COIN_AMOUNT_MENU_OPENED = new Vector3(-0.6f, 2.63f, 1f);
			COIN_AMOUNT_MENU_CLOSED = new Vector3(3f, 2.63f, 1f);
			DIAMOND_AMOUNT_MENU_OPENED = new Vector3(-0.6f, 2f, 1f);
			DIAMOND_AMOUNT_MENU_CLOSED = new Vector3(6f, 2f, 1f);
			DIAMOND_AMOUNT_MENU_CLOSED_SHOW = new Vector3(3f, 2f, 1f);
			CLOSE_MENU_BUTTON_POSITION = new Vector3(-3.8f, 0.023f, 0f);
			SALE_COUNTER_OPENED = new Vector3(-0.038f, -2.728f, -1.9f);
			SALE_COUNTER_CLOSED = new Vector3(-0.038f, -4f, -1.9f);
		}
		else if (instance.deviceType == DeviceType.Android)
		{
			HEART_AMOUNT_MENU_OPENED = new Vector3(-2.749386f, 2.2f, -1f);
			HEART_AMOUNT_MENU_CLOSED = new Vector3(-6f, 2.2f, -1f);
			COIN_AMOUNT_MENU_OPENED = new Vector3(0.3702922f, 2.3f, 1f);
			COIN_AMOUNT_MENU_CLOSED = new Vector3(3.596378f, 2.3f, 1f);
			DIAMOND_AMOUNT_MENU_OPENED = new Vector3(0.3702922f, 1.678236f, 1f);
			DIAMOND_AMOUNT_MENU_CLOSED = new Vector3(17f, 1.678236f, 1f);
			DIAMOND_AMOUNT_MENU_CLOSED_SHOW = new Vector3(3.596378f, 1.678236f, 1f);
			CLOSE_MENU_BUTTON_POSITION = new Vector3(-2.504406f, 0.023f, 0f);
			SALE_COUNTER_OPENED = new Vector3(-0.038f, -2.423f, -1.9f);
			SALE_COUNTER_CLOSED = new Vector3(-0.038f, -4f, -1.9f);
			PREVIOUS_WEAPON_BUTTON_ON = new Vector3(-3.062668f, 2.308048f, -1f);
		}
		WEAPON_LIST_POSITION = weaponList[WeaponCategory.Office].transform.localPosition;
		foreach (int value in Enum.GetValues(typeof(WeaponCategory)))
		{
			weaponList[(WeaponCategory)value].transform.position = OFF_SCREEN_VECTOR;
		}
		weaponList[WeaponCategory.Office].transform.localPosition = WEAPON_LIST_POSITION;
		categoryOfficeButton.SetState(1);
		categoryGunButton.SetState(0);
		categoryKnifeButton.SetState(0);
		categoryFoodButton.SetState(0);
		categoryMiscButton.SetState(0);
		foreach (int value2 in Enum.GetValues(typeof(StoreCategory)))
		{
			storeList[(StoreCategory)value2].transform.position = OFF_SCREEN_VECTOR;
		}
		storeList[StoreCategory.Coin].transform.localPosition = WEAPON_LIST_POSITION;
		categoryStoreCoinButton.SetState(0);
		categoryStoreBossButton.SetState(0);
		mode = HUDMode.Select;
		isMenuOpened = false;
		BringInWeaponsMenu();
		fakeButton.transform.localScale = new Vector3(4.5f, 10f, 1f);
		fakeButton2.transform.localScale = new Vector3(3.3f, 1f, 1f);
		closeMenuButton.transform.localScale = new Vector3(6.5f, 10.5f, 1f);
		closeMenuButton.transform.localPosition = OFF_SCREEN_VECTOR;
		reviveAmount.Text = GameController.instance.ReviveCount.ToString();
		AddCash(0f);
		AddDiamond(0f);
		coinIcon.renderer.enabled = false;
		GHUtility.MoveTo(diamondText.gameObject, DIAMOND_AMOUNT_MENU_CLOSED, 0f);
		CreateWeaponList();
		CreateStoreList();
		int currentObjSet = instance.CurrentObjSet;
		CreateObjectivePrefabs();
		LoadObjectiveSet(currentObjSet);
		LoadOptions();
		LoadFavBar();
		isFavOpened = false;
		if (instance.CanShowDiamonds())
		{
			isHUDDiamondItemsOn = true;
		}
		UpdatePreviousWeaponButtonLocation();
		if (instance.playerLanguage != 0)
		{
			ChangeLanguage(instance.playerLanguage);
		}
	}

	private void Update()
	{
		if (GameController.instance.isTestMode)
		{
			if (Input.GetKeyDown("t"))
			{
				PreviousWeaponDelegate();
			}
			else if (Input.GetKeyDown("y"))
			{
				MonoBehaviour.print("testing y: remove cash by 10000");
				AddCash(-10000f);
			}
			else if (Input.GetKeyDown("-"))
			{
				MonoBehaviour.print("testing -: add cash by 500");
				GameController.instance.resetCoins();
				GameController.instance.resetDiamonds();
				AddCash(500f);
				AddDiamond(500f);
			}
			else if (Input.GetKeyDown("="))
			{
				MonoBehaviour.print("testing y: remove cash by 10000");
				AddCash(10000f);
			}
			else if (Input.GetKeyDown("l"))
			{
				bool[] newUnlockedWeapons = GameController.instance.NewUnlockedWeapons;
				for (int i = 0; i < newUnlockedWeapons.Length; i++)
				{
					if (newUnlockedWeapons[i])
					{
						MonoBehaviour.print("@@@ weapon:" + (WeaponType)i);
					}
				}
			}
		}
		Vector3 position = HUDWallTransform.position;
		position.x = MainMenuTransform.position.x;
		HUDWallTransform.position = position;
		if (logoButtonIsHolding && logoButtonHoldTimer < 3f)
		{
			logoButtonHoldTimer += Time.deltaTime;
		}
	}

	private void FixedUpdate()
	{
	}

	private void AddCash(float amount)
	{
		StopCoroutine("WaitAndAddCash");
		StartCoroutine("WaitAndAddCash", amount);
	}

	private IEnumerator WaitAndAddCash(float amount)
	{
		bool isPositive = true;
		if (amount < 0f)
		{
			isPositive = false;
		}
		float currentCoinAmount = GameController.instance.Coins;
		GameController.instance.IncrementCoins(amount);
		amount = Math.Abs(amount);
		float incrementAmount = 0.02f * amount;
		if (amount <= 5f)
		{
			incrementAmount = 5f;
		}
		float competionTime = 0.2f;
		float secondPerIncrementAmount = competionTime / (amount / incrementAmount);
		int gcCoinInt = (int)GameController.instance.Coins;
		for (float i = incrementAmount - 1f; i < amount; i += incrementAmount)
		{
			currentCoinAmount = ((!isPositive) ? (currentCoinAmount - incrementAmount) : (currentCoinAmount + incrementAmount));
			int newInt = (int)currentCoinAmount;
			if ((newInt < gcCoinInt && isPositive) || (newInt > gcCoinInt && !isPositive))
			{
				coinText.Text = newInt.ToString();
			}
			yield return new WaitForSeconds(secondPerIncrementAmount);
		}
		coinText.Text = gcCoinInt.ToString();
	}

	private void AddDiamond(float amount)
	{
		StopCoroutine("WaitAndAddDiamond");
		StartCoroutine("WaitAndAddDiamond", amount);
	}

	private IEnumerator WaitAndAddDiamond(float amount)
	{
		bool isPositive = true;
		if (amount < 0f)
		{
			isPositive = false;
		}
		float currentDiamondAmount = GameController.instance.Diamonds;
		GameController.instance.IncrementDiamonds(amount);
		amount = Math.Abs(amount);
		float incrementAmount = 0.02f * amount;
		if (amount <= 5f)
		{
			incrementAmount = 5f;
		}
		float competionTime = 0.2f;
		float secondPerIncrementAmount = competionTime / (amount / incrementAmount);
		int gcDiamondInt = (int)GameController.instance.Diamonds;
		for (float i = incrementAmount - 1f; i < amount; i += incrementAmount)
		{
			currentDiamondAmount = ((!isPositive) ? (currentDiamondAmount - incrementAmount) : (currentDiamondAmount + incrementAmount));
			int newInt = (int)currentDiamondAmount;
			if ((newInt < gcDiamondInt && isPositive) || (newInt > gcDiamondInt && !isPositive))
			{
				diamondText.Text = newInt.ToString();
			}
			yield return new WaitForSeconds(secondPerIncrementAmount);
		}
		diamondText.Text = gcDiamondInt.ToString();
		if (!isMenuOpened)
		{
			StopCoroutine("BringOutDiamondTextForDiamondEarn");
			StartCoroutine("BringOutDiamondTextForDiamondEarn");
		}
	}

	private void AddHeart(int amount)
	{
		GameController.instance.ReviveCount += amount;
		reviveAmount.Text = GameController.instance.ReviveCount.ToString();
	}

	public void TouchBegan(int touchIndex, Vector3 touchPosition, GameObject touchedObject)
	{
	}

	public void TouchStationary(int touchIndex, Vector3 touchPosition, GameObject touchedObject)
	{
	}

	public void TouchMoved(int touchIndex, Vector3 touchPosition, GameObject touchedObject)
	{
	}

	public void TouchEnded(int touchIndex, Vector3 touchPosition, GameObject touchedObject)
	{
		if (languageFakeButton != null && touchedObject == languageFakeButton.gameObject)
		{
			CloseLanguagePanel(null);
		}
	}

	private void CreateWeaponList()
	{
		Dictionary<WeaponType, WeaponInfo> weaponInfo = GameController.instance.WeaponInfo;
		GameObject[] array = new GameObject[GHConst.WEAPON_COUNT];
		weapons = new GameObject[GHConst.WEAPON_COUNT];
		weaponNames = new SpriteText[GHConst.WEAPON_COUNT];
		for (int i = 0; i < GHConst.WEAPON_COUNT; i++)
		{
			if (weaponInfo.ContainsKey((WeaponType)i))
			{
				array[i] = CreateWeapon(weaponInfo[(WeaponType)i].WeaponType.ToString());
			}
		}
		foreach (int value in Enum.GetValues(typeof(WeaponCategory)))
		{
			WeaponInfo[] array2 = GameController.instance.GetWeaponList((WeaponCategory)value);
			for (int j = 0; j < array2.Length; j += 2)
			{
				GameObject gameObject = new GameObject().AddComponent<UIListItemContainer>().gameObject;
				gameObject.name = "ListContainer" + j;
				gameObject.layer = 8;
				int weaponType = (int)array2[j].WeaponType;
				GameObject gameObject2 = array[weaponType];
				if (gameObject2 != null)
				{
					gameObject2.transform.parent = gameObject.transform;
					GameObject gameObject3 = PopulateWeaponGUI(gameObject2, array2[j], new Vector3(-0.85f, 0f, 0f));
					weapons[weaponType] = gameObject3;
				}
				if (j + 1 < array2.Length)
				{
					weaponType = (int)array2[j + 1].WeaponType;
					gameObject2 = array[weaponType];
					if (gameObject2 != null)
					{
						gameObject2.transform.parent = gameObject.transform;
						GameObject gameObject4 = PopulateWeaponGUI(gameObject2, array2[j + 1], new Vector3(0.85f, 0f, 0f));
						weapons[weaponType] = gameObject4;
					}
				}
				weaponList[(WeaponCategory)value].AddItem(gameObject);
			}
		}
	}

	private GameObject CreateWeapon(string iWeaponName)
	{
		string text = "Prefabs/HUD/Weapons/Menu" + iWeaponName + "Prefab";
		GameObject gameObject = Resources.Load(text) as GameObject;
		if (gameObject != null)
		{
			GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject) as GameObject;
			gameObject2.name = iWeaponName;
			gameObject2.layer = 8;
			return gameObject2;
		}
		if (iWeaponName != "Scissors" && iWeaponName != "HairDryer" && iWeaponName != "SalonChair")
		{
			Debug.LogError("Prefab is null: " + text);
		}
		return null;
	}

	private GameObject PopulateWeaponGUI(GameObject weapon, WeaponInfo info, Vector3 pos)
	{
		UIListItemContainer component = weapon.transform.parent.gameObject.GetComponent<UIListItemContainer>();
		string text = weapon.name;
		UIButton component2 = weapon.GetComponent<UIButton>();
		weapon.name = "icon" + text;
		weapon.transform.localPosition = pos;
		UIButton component3 = (UnityEngine.Object.Instantiate(prefabWeaponFakeButton) as GameObject).GetComponent<UIButton>();
		component3.name = info.WeaponType.ToString();
		component3.SetValueChangedDelegate(WeaponDelegate);
		component3.transform.localScale = new Vector3(16f, 18f, 15f);
		component3.transform.localPosition = new Vector3(pos.x, pos.y - 0.17f, component3.transform.position.z);
		component.MakeChild(component3.gameObject);
		Hashtable hashtable = new Hashtable();
		hashtable.Add("weaponName", text);
		hashtable.Add("isWeaponInMostRecent", false);
		hashtable.Add("indexInMostRecentList", null);
		hashtable.Add("isWeaponInFav", false);
		hashtable.Add("weaponColor", component2.Color);
		component3.data = hashtable;
		SpriteText component4 = (UnityEngine.Object.Instantiate(prefabWeaponTextCost) as GameObject).GetComponent<SpriteText>();
		component4.name = "cost" + text;
		component4.transform.localPosition = new Vector3(pos.x, pos.y - 0.3f, pos.z - 0.1f);
		component.MakeChild(component4.gameObject);
		UIButton component5 = (UnityEngine.Object.Instantiate(prefabCoinIcon) as GameObject).GetComponent<UIButton>();
		component5.name = "coin" + text;
		component5.transform.localPosition = OFF_SCREEN_VECTOR;
		component.MakeChild(component5.gameObject);
		GameObject gameObject = UnityEngine.Object.Instantiate(prefabUpgradeIcon) as GameObject;
		gameObject.name = "upgradeIcon" + text;
		component.MakeChild(gameObject);
		float num = 0.3f;
		gameObject.transform.localScale = new Vector3(num, num, num);
		Vector3 position = component2.transform.position;
		gameObject.transform.Translate(position.x - 0.45f, position.y - 0.75f, position.z - 0.05f);
		gameObject.renderer.enabled = false;
		SpriteText component6 = (UnityEngine.Object.Instantiate(prefabWeaponTextName) as GameObject).GetComponent<SpriteText>();
		if (GameController.instance.playerLanguage != 0)
		{
			FontController fontController = GameController.instance.fontController;
			component6.SetFont(fontController.GetWeaponNameFont(), fontController.GetWeaponNameMaterial());
			component6.SetCharacterSize(fontController.GetWeaponNameFontSize());
		}
		int playerLanguage = (int)GameController.instance.playerLanguage;
		component6.Text = info.WeaponName[playerLanguage];
		component6.name = "name" + text;
		component6.transform.localPosition = new Vector3(pos.x, pos.y - 0.55f, pos.z - 0.2f);
		component.MakeChild(component6.gameObject);
		weaponNames[(int)info.WeaponType] = component6;
		for (int i = 0; i < info.MaxLevel; i++)
		{
			CreateStar(prefabBlackStar, i, component3.gameObject);
		}
		if (info.CurrentLevel <= -1)
		{
			component2.Color = COLOR_DIM;
			if (info.CostRealMoney > -1f)
			{
				UIButton component7 = (UnityEngine.Object.Instantiate(prefabDiamondIcon) as GameObject).GetComponent<UIButton>();
				component7.name = "diamondIcon" + text;
				component7.transform.localPosition = OFF_SCREEN_VECTOR;
				component.MakeChild(component7.gameObject);
				FontController fontController2 = GameController.instance.fontController;
				component4.SetFont(fontController2.GetDiamondCostFont(), fontController2.GetDiamondCostMaterial());
				if (!GameController.instance.CanShowDiamonds())
				{
					HideWeaponCost(weapon);
					GameObject gameObject2 = UnityEngine.Object.Instantiate(prefabLockIcon) as GameObject;
					gameObject2.name = "LockIcon" + text;
					gameObject2.transform.parent = component3.transform.parent;
					gameObject2.transform.localPosition = component3.transform.localPosition;
				}
				else
				{
					component4.Text = info.CostRealMoney.ToString();
					float width = component4.GetWidth(component4.Text);
					component7.renderer.enabled = true;
					component7.transform.position = component4.transform.position + new Vector3((0f - width) / 2f - 0.15f, 0.02f, 0f);
				}
			}
			else if (info.CostCoin[0] == -1f)
			{
				component4.Text = "Coming\nSoon";
			}
			else
			{
				FontController fontController3 = GameController.instance.fontController;
				component4.SetFont(fontController3.GetCoinCostFont(), fontController3.GetCoinCostMaterial());
				component4.Text = info.CostCoin[0].ToString();
				float width2 = component4.GetWidth(component4.Text);
				component5.transform.position = component4.transform.position + new Vector3((0f - width2) / 2f - 0.15f, 0.02f, 0f);
			}
		}
		else
		{
			for (int j = 0; j < info.MaxLevel; j++)
			{
				if (j >= 0 && j <= info.CurrentLevel)
				{
					CreateStar(prefabYellowStar, j, component3.gameObject);
				}
			}
		}
		return component3.gameObject;
	}

	private GameObject CreateStar(GameObject prefabStar, int starIndex, GameObject weapon)
	{
		UIListItemContainer component = weapon.transform.parent.GetComponent<UIListItemContainer>();
		GameObject gameObject = UnityEngine.Object.Instantiate(prefabStar) as GameObject;
		gameObject.transform.parent = component.transform;
		component.AddChild(gameObject);
		Vector3 position = weapon.transform.position;
		float num = (float)starIndex * 0.2f;
		gameObject.transform.Translate(position.x - 0.2f + num, position.y - 0.58f, position.z);
		return gameObject;
	}

	private void TurnOnFavMode(bool turnON)
	{
		GameController instance = GameController.instance;
		Dictionary<WeaponType, WeaponInfo> weaponInfo = instance.WeaponInfo;
		if (!turnON)
		{
			favWeaponGroup.transform.localPosition -= OFF_SCREEN_VECTOR;
			mode = HUDMode.Select;
			for (int i = 0; i < weaponInfo.Count; i++)
			{
				if (!(weapons[i] == null))
				{
					RemoveIconFromWeapon(weapons[i], prefabHeartIcon);
					UIButton component = weapons[i].GetComponent<UIButton>();
					Hashtable hashtable = (Hashtable)component.Data;
					if (weaponInfo[(WeaponType)i].CurrentLevel <= -1)
					{
						component.Color = COLOR_DIM;
					}
					else
					{
						component.Color = (Color)hashtable["weaponColor"];
					}
				}
			}
			return;
		}
		favWeaponGroup.transform.localPosition = FAV_BAR_LEFT;
		mode = HUDMode.Favourite;
		for (int j = 0; j < weaponInfo.Count; j++)
		{
			if (!(weapons[j] == null))
			{
				RemoveIconFromWeapon(weapons[j], prefabUpgradeIcon);
				UIButton component2 = weapons[j].GetComponent<UIButton>();
				Hashtable hashtable2 = (Hashtable)component2.Data;
				if (Convert.ToBoolean(hashtable2["isWeaponInFav"]))
				{
					component2.Color = Color.cyan;
				}
				else if (weaponInfo[(WeaponType)j].CurrentLevel > -1)
				{
					AddIconToWeapon(weapons[j]);
				}
			}
		}
	}

	private void TurnOnUpgradeMode(bool isTurnOn)
	{
		GameController instance = GameController.instance;
		Dictionary<WeaponType, WeaponInfo> weaponInfo = instance.WeaponInfo;
		GHUtility.PlaySound(Sound.soundButtonClick1);
		if (!isTurnOn)
		{
			favWeaponGroup.transform.localPosition = OFF_SCREEN_VECTOR;
			mode = HUDMode.Select;
			GameObject[] array = weapons;
			foreach (GameObject gameObject in array)
			{
				if (!(gameObject == null))
				{
					RemoveIconFromWeapon(gameObject);
				}
			}
			for (int j = 0; j < weapons.Length; j++)
			{
				if (!(weapons[j] == null) && weaponInfo[(WeaponType)j].CurrentLevel > -1)
				{
					HideWeaponCost(weapons[j]);
				}
			}
		}
		else
		{
			favWeaponGroup.transform.localPosition = OFF_SCREEN_VECTOR;
			mode = HUDMode.Upgrade;
			for (int k = 0; k < weapons.Length; k++)
			{
				if (weapons[k] == null)
				{
					continue;
				}
				WeaponType weaponType = (WeaponType)k;
				if (weaponInfo[weaponType].CostRealMoney > -1f && !GameController.instance.CanShowDiamonds())
				{
					continue;
				}
				if (weaponInfo[weaponType].CostRealMoney > -1f && GameController.instance.CanShowDiamonds() && weaponInfo[weaponType].CurrentLevel < 0)
				{
					AddIconToWeapon(weapons[k]);
				}
				else if (weaponInfo[weaponType].CurrentLevel < weaponInfo[weaponType].MaxLevel - 1 && weaponInfo[weaponType].CostCoin[0] != -1f)
				{
					AddIconToWeapon(weapons[k]);
					float num = weaponInfo[weaponType].CostCoin[weaponInfo[weaponType].CurrentLevel + 1];
					if (weaponInfo[weaponType].CurrentLevel < 0 && instance.GetOnSalePercentage(weaponType) >= 1f)
					{
						num = (int)(num - instance.GetOnSalePercentage(weaponType) * 0.01f * num);
					}
					ShowWeaponCost(weapons[k], num);
				}
			}
			if (instance.GetWeaponsUpgraded() < 2)
			{
				string text = instance.GetLocalizedString(38) + "\n" + instance.GetLocalizedString(39) + "\n" + instance.GetLocalizedString(40);
				BringInBubblePanel(text);
			}
		}
		for (int l = 0; l < GHConst.WEAPON_CATEGORY_COUNT; l++)
		{
			weaponList[(WeaponCategory)l].UpdateCamera();
		}
	}

	private void AddIconToWeapon(GameObject weapon)
	{
		Transform transform = weapon.transform.parent.FindChild("upgradeIcon" + weapon.name);
		if (transform != null)
		{
			transform.gameObject.renderer.enabled = true;
		}
	}

	private void RemoveIconFromWeapon(GameObject weapon)
	{
		Transform transform = weapon.transform.parent.FindChild("upgradeIcon" + weapon.name);
		if (transform != null)
		{
			transform.gameObject.renderer.enabled = false;
		}
	}

	private void RemoveIconFromWeapon(GameObject weapon, GameObject prefabIcon)
	{
		Transform transform = weapon.transform.parent.FindChild(prefabIcon.name + weapon.name);
		if (transform != null)
		{
			UIListItemContainer component = transform.gameObject.transform.parent.gameObject.GetComponent<UIListItemContainer>();
			component.RemoveChild(transform.gameObject);
			UnityEngine.Object.Destroy(transform.gameObject);
		}
	}

	private void WeaponDelegate(IUIObject obj)
	{
		if (mode == HUDMode.Favourite)
		{
			FavouriteWeapon(obj.gameObject);
		}
		else if (mode == HUDMode.Upgrade)
		{
			UpgradeWeapon(obj.gameObject);
		}
		else if (mode == HUDMode.Select)
		{
			WeaponInfo weaponInfo = GetWeaponInfo(obj.name);
			if (weaponInfo.CurrentLevel >= 0)
			{
				SelectWeapon(obj.gameObject);
				MakeBossTalkWhenSelectingWeapon(weaponInfo.WeaponType);
			}
			else
			{
				BuyWeapon(obj.gameObject);
			}
		}
	}

	private void MakeBossTalkWhenSelectingWeapon(WeaponType iWeapon)
	{
		float num = 0.25f;
		bool flag = true;
		if (iWeapon == WeaponType.Arrow)
		{
			if (flag && Random.value < num)
			{
				new MessageMakeBossTalk(BossText.ArrowSelected, BossSound.None, BossExpression.Mad);
			}
			flag = false;
		}
		if (flag && Random.value < num)
		{
			int num2 = Random.Range(1, 5);
			if (num2 == 1)
			{
				new MessageMakeBossTalk(BossText.Swear, BossSound.None, BossExpression.Sad);
			}
			else if (num2 <= 2)
			{
				new MessageMakeBossTalk(BossText.OhNo, BossSound.None, BossExpression.Sad);
			}
			else if (num2 <= 5)
			{
				new MessageMakeBossTalk(BossText.MadComment, BossSound.None, BossExpression.Mad);
			}
		}
	}

	private void BuyWeapon(GameObject weapon)
	{
		GameController instance = GameController.instance;
		WeaponInfo weaponInfo = GetWeaponInfo(weapon.name);
		UIButton component = weapon.GetComponent<UIButton>();
		Transform transform = weapon.transform.parent.FindChild("icon" + weapon.name);
		UIButton component2 = transform.gameObject.GetComponent<UIButton>();
		WeaponType weaponType = weaponInfo.WeaponType;
		float coins = GameController.instance.Coins;
		float diamonds = GameController.instance.Diamonds;
		bool flag = false;
		float num = weaponInfo.CostCoin[0];
		if (instance.GetOnSalePercentage(weaponType) >= 1f)
		{
			num = (int)(num - instance.GetOnSalePercentage(weaponType) * 0.01f * num);
		}
		float num2 = weaponInfo.CostRealMoney;
		if (num2 > -1f && instance.GetOnSalePercentage(weaponType) >= 1f)
		{
			num2 = (int)(num2 - instance.GetOnSalePercentage(weaponType) * 0.01f * num2);
		}
		if (num2 > -1f)
		{
			if (diamonds >= num2 && instance.CanShowDiamonds())
			{
				flag = true;
				AddDiamond(0f - num2);
				Transform transform2 = weapon.transform.parent.FindChild("cost" + weapon.name);
				if (transform2 != null)
				{
					SpriteText component3 = transform2.GetComponent<SpriteText>();
					FontController fontController = instance.fontController;
					component3.SetFont(fontController.GetCoinCostFont(), fontController.GetCoinCostMaterial());
				}
				Transform transform3 = weapon.transform.parent.FindChild("diamondIcon" + weapon.name);
				if (transform3 != null)
				{
					transform3.renderer.enabled = false;
				}
			}
			else
			{
				MonoBehaviour.print("=====NOT AVAILBABE FOR PURCHASE or NEED MORE DIAMONDS=====");
				if (GameController.instance.CanShowDiamonds())
				{
					new MessageMakeBossTalk(BossText.NeedMoreCash, BossSound.None, BossExpression.Taunt);
					CheckIfNeedToBringUpCoinCategory();
				}
				GHUtility.PlaySound(Sound.soundFail);
			}
		}
		else
		{
			if (weaponInfo.CostCoin[0] == -1f)
			{
				return;
			}
			if (coins >= num)
			{
				flag = true;
				AddCash(0f - num);
			}
			else
			{
				new MessageMakeBossTalk(BossText.NeedMoreCash, BossSound.None, BossExpression.Taunt);
				CheckIfNeedToBringUpCoinCategory();
				GHUtility.PlaySound(Sound.soundFail);
			}
		}
		if (flag)
		{
			instance.LogFlurryEvent("FLURRY_EVENT_WEAPON_PURCHASED_" + weapon.name);
			weaponInfo.CurrentLevel = 0;
			CreateStar(prefabYellowStar, weaponInfo.CurrentLevel, weapon);
			HideWeaponCost(weapon);
			Hashtable hashtable = (Hashtable)component.Data;
			Debug.Log("weapon" + component.name + "  weapondata: " + hashtable);
			component2.Color = (Color)hashtable["weaponColor"];
			instance.IncrementWeaponsBought();
			GHUtility.PlaySound(Sound.SoundPurchase);
			new MessageSelectWeapon(weaponInfo.WeaponType);
			MonoBehaviour.print("gc on sale:" + instance.isSalesOn + " percent: " + instance.GetOnSalePercentage(weaponInfo.WeaponType));
			if (instance.isSalesOn && instance.GetOnSalePercentage(weaponInfo.WeaponType) > 0.5f)
			{
				MonoBehaviour.print("bought:" + weaponInfo.WeaponName);
				RemoveNewIconForWeapon(weaponInfo);
				instance.NewUnlockedWeapons[(int)weaponInfo.WeaponType] = true;
				RefreshStore();
			}
			instance.saveGame();
		}
	}

	private void UnlockWeapon(WeaponType iWeaponType)
	{
		GameController instance = GameController.instance;
		WeaponInfo weaponInfo = GetWeaponInfo(iWeaponType.ToString());
		GameObject gameObject = weapons[(int)iWeaponType];
		UIButton component = gameObject.GetComponent<UIButton>();
		weaponInfo.CurrentLevel = 0;
		CreateStar(prefabYellowStar, weaponInfo.CurrentLevel, gameObject);
		HideWeaponCost(gameObject);
		instance.IncrementWeaponsBought();
		Transform transform = gameObject.transform.parent.FindChild("icon" + gameObject.name);
		UIButton component2 = transform.gameObject.GetComponent<UIButton>();
		Hashtable hashtable = (Hashtable)component.Data;
		component2.Color = (Color)hashtable["weaponColor"];
	}

	private void UnlockDiamondWeapon(WeaponType iWeaponType)
	{
		WeaponInfo weaponInfo = GetWeaponInfo(iWeaponType.ToString());
		GameObject gameObject = weapons[(int)iWeaponType];
		if (gameObject == null)
		{
			Debug.LogError(string.Concat("Weaopon: ", iWeaponType, "   not found in UnlockDiamondWeapon"));
			return;
		}
		Transform transform = gameObject.transform.parent.FindChild("LockIcon" + gameObject.name);
		if (transform != null)
		{
			transform.localPosition = OFF_SCREEN_VECTOR;
			transform.renderer.enabled = false;
		}
		Transform transform2 = gameObject.transform.parent.FindChild("cost" + gameObject.name);
		if (transform2 != null)
		{
			SpriteText component = transform2.GetComponent<SpriteText>();
			component.Text = weaponInfo.CostRealMoney.ToString();
			float width = component.GetWidth(component.Text);
			Transform transform3 = gameObject.transform.parent.FindChild("diamondIcon" + gameObject.name);
			if (transform3 != null)
			{
				UIButton component2 = transform3.GetComponent<UIButton>();
				component2.transform.localPosition = component.transform.localPosition + new Vector3((0f - width) / 2f - 0.15f, 0.02f, 0f);
			}
		}
	}

	private void ShowWeaponPack(StoreItem iStoreItem)
	{
		if (GameController.instance.GetStoreItemPurchaseCount(iStoreItem) > 0)
		{
			MonoBehaviour.print(string.Concat(iStoreItem, " is already purchased. Don't show ads"));
			return;
		}
		MonoBehaviour.print("Showing ads for:" + iStoreItem);
		currentSelectedWeaponPack = iStoreItem;
		FontController fontController = GameController.instance.fontController;
		GameObject original = Resources.Load("Prefabs/MISC/AlertPanel/WeaponPackPanelPrefab") as GameObject;
		GameObject gameObject = UnityEngine.Object.Instantiate(original) as GameObject;
		if (gameObject == null)
		{
			Debug.LogError("Alert Panel prefab not found!");
			return;
		}
		if (GameController.instance.deviceType == DeviceType.iPad)
		{
			gameObject.transform.localPosition += new Vector3(0f, 1.09f, 0f);
		}
		Transform transform = gameObject.transform;
		SpriteText component = transform.FindChild("Description").GetComponent<SpriteText>();
		component.SetFont(fontController.GetAlertPanelDescriptionFont(), fontController.GetAlertPanelDescriptionMaterial());
		component.SetCharacterSize(fontController.GetAlertPanelDescriptionFontSize());
		tk2dSprite component2 = transform.FindChild("Image").GetComponent<tk2dSprite>();
		component2.spriteId = component2.GetSpriteIdByName(iStoreItem.ToString() + "Image");
		UIButton component3 = transform.FindChild("OkayButton").GetComponent<UIButton>();
		component3.SetValueChangedDelegate(WeaponPackOkayButtonDelegate);
		UIButton component4 = transform.FindChild("CloseButton").GetComponent<UIButton>();
		component4.SetValueChangedDelegate(WeaponPackCloseButtonDelegate);
		UIButton component5 = transform.FindChild("FakeButton").GetComponent<UIButton>();
		component5.width = 10f;
		component5.height = 7f;
		GameController.alertPanelZ -= 0.2f;
		transform.localPosition = new Vector3(transform.localPosition.x, transform.localPosition.y, GameController.alertPanelZ);
		if (GameController.alertPanelZ < -14f)
		{
			GameController.alertPanelZ = -7.2f;
		}
	}

	private void WeaponPackOkayButtonDelegate(IUIObject obj)
	{
		GHUtility.PlaySound(Sound.soundButtonClick1);
		UnityEngine.Object.DestroyObject(obj.transform.parent.gameObject);
	}

	private void WeaponPackCloseButtonDelegate(IUIObject obj)
	{
		GHUtility.PlaySound(Sound.soundButtonClick1);
		UnityEngine.Object.DestroyObject(obj.transform.parent.gameObject);
	}

	private void UpgradeWeapon(GameObject weapon)
	{
		WeaponInfo weaponInfo = GetWeaponInfo(weapon.name);
		Debug.Log("Upgrading weapon: " + weaponInfo.WeaponName);
		if (weaponInfo.CurrentLevel == weaponInfo.MaxLevel - 1 || weaponInfo.CostCoin[0] == -1f)
		{
			return;
		}
		float num = weaponInfo.CostCoin[weaponInfo.CurrentLevel + 1];
		float costRealMoney = weaponInfo.CostRealMoney;
		if (costRealMoney > -1f && weaponInfo.CurrentLevel <= -1)
		{
			if (GameController.instance.CanShowDiamonds())
			{
				if (GameController.instance.Diamonds < costRealMoney)
				{
					new MessageMakeBossTalk(BossText.NeedMoreCash, BossSound.None, BossExpression.Taunt);
					GHUtility.PlaySound(Sound.soundFail);
				}
				else
				{
					BuyWeapon(weapon);
					ShowWeaponCost(weapon, weaponInfo.CostCoin[weaponInfo.CurrentLevel + 1]);
				}
			}
			else
			{
				MonoBehaviour.print("=====NOT AVAILBABE FOR PURCHASE=====");
				GHUtility.PlaySound(Sound.soundButtonClick1);
			}
		}
		else if (GameController.instance.Coins < num)
		{
			new MessageMakeBossTalk(BossText.NeedMoreCash, BossSound.None, BossExpression.Taunt);
			GHUtility.PlaySound(Sound.soundFail);
		}
		else if (weaponInfo.CurrentLevel <= -1)
		{
			BuyWeapon(weapon);
			ShowWeaponCost(weapon, weaponInfo.CostCoin[weaponInfo.CurrentLevel + 1]);
		}
		else if (weaponInfo.CurrentLevel >= 0 && weaponInfo.CurrentLevel < weaponInfo.MaxLevel)
		{
			AddCash(0f - num);
			GHUtility.PlaySound(Sound.SoundPurchase);
			weaponInfo.CurrentLevel++;
			CreateStar(prefabYellowStar, weaponInfo.CurrentLevel, weapon);
			if (weaponInfo.CurrentLevel >= weaponInfo.MaxLevel - 1)
			{
				HideWeaponCost(weapon);
				RemoveIconFromWeapon(weapon);
			}
			else
			{
				ShowWeaponCost(weapon, weaponInfo.CostCoin[weaponInfo.CurrentLevel + 1]);
			}
			if (weaponInfo.CurrentLevel == 1)
			{
				GameController.instance.IncrementWeaponsUpgrade();
			}
			if (weaponInfo.CurrentLevel >= 0)
			{
				new MessageSelectWeapon(weaponInfo.WeaponType);
			}
			TurnOnUpgradeMode(isTurnOn: false);
			GameController.instance.saveGame();
			WeaponController component = GameObject.Find("PlaySceneController").GetComponent<WeaponController>();
			component.destroyAllWeapons();
		}
		for (int i = 0; i < GHConst.WEAPON_CATEGORY_COUNT; i++)
		{
			weaponList[(WeaponCategory)i].UpdateCamera();
		}
	}

	private void SelectWeapon(GameObject weapon)
	{
		GameController.instance.LogFlurryEvent("FLURRY_EVENT_WEAPON_SELECTED_" + weapon.name);
		WeaponInfo weaponInfo = GetWeaponInfo(weapon.name);
		new MessageSelectWeapon(weaponInfo.WeaponType);
		GHUtility.PlaySound(Sound.soundButtonClick1);
		RemoveNewIconForWeapon(weaponInfo);
		CloseMenu();
		UpdatePreviousWeaponButtonLocation();
	}

	private GameObject GetWeapon(string iWeaponName)
	{
		GameObject[] array = weapons;
		foreach (GameObject gameObject in array)
		{
			if (!(gameObject == null) && gameObject.name == iWeaponName)
			{
				return gameObject;
			}
		}
		return null;
	}

	private WeaponInfo GetWeaponInfo(string name)
	{
		Dictionary<WeaponType, WeaponInfo> weaponInfo = GameController.instance.WeaponInfo;
		object @enum = GHUtility.GetEnum(typeof(WeaponType), name);
		if (@enum != null && weaponInfo.ContainsKey((WeaponType)(int)@enum))
		{
			return weaponInfo[(WeaponType)(int)@enum];
		}
		return null;
	}

	private void ShowWeaponCost(GameObject weapon, float cost)
	{
		GameController instance = GameController.instance;
		Transform transform = weapon.transform.parent.FindChild("cost" + weapon.name);
		if (transform != null)
		{
			SpriteText component = transform.GetComponent<SpriteText>();
			component.Text = cost.ToString();
			float width = component.GetWidth(component.Text);
			UIButton component2 = weapon.transform.parent.FindChild("coin" + weapon.name).GetComponent<UIButton>();
			component2.transform.position = component.transform.position + new Vector3((0f - width) / 2f - 0.15f, 0.02f, 0f);
		}
	}

	private void HideWeaponCost(GameObject weapon)
	{
		Transform transform = weapon.transform.parent.FindChild("cost" + weapon.name);
		if (transform != null)
		{
			SpriteText component = transform.GetComponent<SpriteText>();
			component.Text = string.Empty;
		}
		Transform transform2 = weapon.transform.parent.FindChild("coin" + weapon.name);
		if (transform2 != null)
		{
			UIButton component2 = transform2.GetComponent<UIButton>();
			component2.transform.localPosition = OFF_SCREEN_VECTOR;
		}
	}

	private void LogoButtonDelegate(ref POINTER_INFO ptr)
	{
		GameObject gameObject = ptr.targetObj.gameObject;
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.PRESS)
		{
			logoButtonHoldTimer = 0f;
			logoButtonIsHolding = true;
			logoButtonIsShowGHID = false;
			ptr.evt = POINTER_INFO.INPUT_EVENT.NO_CHANGE;
		}
		else if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP || ptr.evt == POINTER_INFO.INPUT_EVENT.RELEASE_OFF)
		{
			if (!logoButtonIsShowGHID)
			{
				GotoFacebook();
				logoButtonIsHolding = false;
			}
		}
		else if (ptr.evt == POINTER_INFO.INPUT_EVENT.NO_CHANGE && logoButtonIsHolding && logoButtonHoldTimer > 3f)
		{
			logoButtonIsHolding = false;
			logoButtonIsShowGHID = true;
			GameController.instance.PromptGHID();
		}
	}

	public string[] GetMostRecentWeapons()
	{
		string[] array = new string[5];
		for (int i = 0; i < favWeaponList.Count; i++)
		{
			UIListItemContainer uIListItemContainer = (UIListItemContainer)favWeaponList.GetItem(i);
			UIButton componentInChildren = uIListItemContainer.GetComponentInChildren<UIButton>();
			Hashtable hashtable = componentInChildren.Data as Hashtable;
			array[i] = hashtable["weaponName"] as string;
		}
		return array;
	}

	public bool[] GetFavWeaponsInMostRecentList()
	{
		bool[] array = new bool[5];
		for (int i = 0; i < favWeaponList.Count; i++)
		{
			UIListItemContainer uIListItemContainer = (UIListItemContainer)favWeaponList.GetItem(i);
			UIButton componentInChildren = uIListItemContainer.GetComponentInChildren<UIButton>();
			Hashtable hashtable = componentInChildren.Data as Hashtable;
			array[i] = Convert.ToBoolean(hashtable["isWeaponInFav"]);
		}
		return array;
	}

	private void LoadFavBar()
	{
		string[] mostRecentWeapons = GameController.instance.GetMostRecentWeapons();
		bool[] favWeapons = GameController.instance.GetFavWeapons();
		if (favWeapons == null || mostRecentWeapons == null)
		{
			return;
		}
		for (int num = mostRecentWeapons.Length - 1; num >= 0; num--)
		{
			string iWeaponName = mostRecentWeapons[num];
			GameObject weapon = GetWeapon(iWeaponName);
			if (weapon != null)
			{
				UIButton component = weapon.GetComponent<UIButton>();
				Hashtable hashtable = component.Data as Hashtable;
				AddWeaponToMostRecent(weapon);
				hashtable["isWeaponInFav"] = favWeapons[num];
			}
		}
	}

	private void FavWeaponBarDelegate(ref POINTER_INFO ptr)
	{
		GameObject gameObject = ptr.targetObj.gameObject;
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.PRESS)
		{
			isHolding = true;
			favWeaponTimer = 0f;
			favWeaponHeld = gameObject.GetComponent<UIButton>();
			ptr.evt = POINTER_INFO.INPUT_EVENT.NO_CHANGE;
			GameObject iGameObject = gameObject.transform.parent.gameObject;
			Vector3 iMagnitude = new Vector3(0f, 0f, 10f);
			float iOscillation = 3f;
			float iDuration = -1f;
			float iDelay = 0f;
			GHUtility.Shake(iGameObject, iMagnitude, iOscillation, iDuration, iDelay);
		}
		else if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP || ptr.evt == POINTER_INFO.INPUT_EVENT.RELEASE_OFF)
		{
			if (isHolding)
			{
				WeaponInfo weaponInfo = GetWeaponInfo(favWeaponHeld.name);
				new MessageSelectWeapon(weaponInfo.WeaponType);
				GHUtility.PlaySound(Sound.soundButtonClick1);
				if (!isMenuOpened)
				{
					SlideOutFavBar();
				}
			}
			isHolding = false;
			GHUtility.StopAnimation(gameObject.transform.parent.gameObject, iEnd: true);
		}
		else if (ptr.evt == POINTER_INFO.INPUT_EVENT.NO_CHANGE && isHolding && favWeaponTimer > 1f && favWeaponHeld != null)
		{
			isHolding = false;
			GHUtility.StopAnimation(gameObject.transform.parent.gameObject, iEnd: true);
			if (IsWeaponFavourite(favWeaponHeld.gameObject))
			{
				RemoveWeaponFromFavourite(favWeaponHeld.gameObject);
			}
			else
			{
				AddWeaponToFavourite(favWeaponHeld.gameObject);
			}
		}
	}

	private void AddWeaponToMostRecent(GameObject weapon)
	{
		UIButton component = weapon.GetComponent<UIButton>();
		Hashtable hashtable = component.Data as Hashtable;
		if (!Convert.ToBoolean(hashtable["indexInMostRecentList"]))
		{
			hashtable["indexInMostRecentList"] = true;
			UIButton component2 = (UnityEngine.Object.Instantiate(prefabFavBlankButtonBg) as GameObject).GetComponent<UIButton>();
			component2.name = weapon.name + "BG";
			component2.gameObject.layer = 8;
			component2.transform.localPosition = new Vector3(0f, 0f, 0f);
			UIButton uIButton = UnityEngine.Object.Instantiate(component) as UIButton;
			uIButton.name = weapon.name;
			uIButton.gameObject.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
			uIButton.transform.localPosition = new Vector3(0f, 0f, -0.1f);
			uIButton.SetInputDelegate(FavWeaponBarDelegate);
			uIButton.gameObject.layer = 8;
			uIButton.gameObject.AddComponent<SphereCollider>();
			uIButton.Data = component.Data;
			UIListItemContainer uIListItemContainer = new GameObject("ListContainer" + weapon.name).AddComponent<UIListItemContainer>();
			uIListItemContainer.MakeChild(component2.gameObject);
			uIListItemContainer.MakeChild(uIButton.gameObject);
			if (favWeaponList.Count >= 5)
			{
				int weaponIndexToBeRemoved = GetWeaponIndexToBeRemoved();
				UIListItemContainer uIListItemContainer2 = (UIListItemContainer)favWeaponList.GetItem(weaponIndexToBeRemoved);
				UIButton componentInChildren = uIListItemContainer2.GetComponentInChildren<UIButton>();
				Hashtable hashtable2 = (Hashtable)componentInChildren.Data;
				hashtable2["isWeaponInMostRecent"] = false;
				favWeaponList.RemoveItem(weaponIndexToBeRemoved, destroy: true, doEasing: false);
				Debug.Log("item: " + weaponIndexToBeRemoved);
			}
			int position = 0;
			favWeaponList.InsertItem(uIListItemContainer, position, doEasing: true);
		}
	}

	private bool IsWeaponFavourite(GameObject weapon)
	{
		UIButton component = weapon.GetComponent<UIButton>();
		Hashtable hashtable = component.Data as Hashtable;
		return Convert.ToBoolean(hashtable["isWeaponInFav"]);
	}

	private void AddWeaponToFavourite(GameObject weapon)
	{
		Debug.Log("add to fav: " + weapon.name);
		UIButton component = weapon.GetComponent<UIButton>();
		Hashtable hashtable = component.Data as Hashtable;
		hashtable["isWeaponInFav"] = true;
		GHUtility.PlaySound(Sound.soundButtonClick1);
	}

	private void RemoveWeaponFromFavourite(GameObject weapon)
	{
		Debug.Log("remove from fav: " + weapon.name);
		UIButton component = weapon.GetComponent<UIButton>();
		Hashtable hashtable = component.Data as Hashtable;
		hashtable["isWeaponInFav"] = false;
		GHUtility.PlaySound(Sound.soundButtonClick1);
	}

	private int GetWeaponIndexToBeRemoved()
	{
		return 0;
	}

	private void FavouriteWeapon(GameObject weapon)
	{
		WeaponInfo weaponInfo = GetWeaponInfo(weapon.name);
		if (weaponInfo.CurrentLevel < 0)
		{
			BringInBubblePanel(weapon.name + " is locked. Cannot add to favourite");
			return;
		}
		UIButton component = weapon.GetComponent<UIButton>();
		Hashtable hashtable = (Hashtable)component.Data;
		bool flag = Convert.ToBoolean(hashtable["isWeaponInFav"]);
		if (!flag)
		{
			RemoveIconFromWeapon(component.gameObject, prefabHeartIcon);
			UIButton component2 = (UnityEngine.Object.Instantiate(prefabFavBlankButtonBg) as GameObject).GetComponent<UIButton>();
			component2.name = component.name + "BG";
			component2.gameObject.layer = 8;
			component2.transform.localPosition = new Vector3(0f, 0f, 0f);
			UIButton uIButton = UnityEngine.Object.Instantiate(component) as UIButton;
			uIButton.name = component.name;
			uIButton.width *= 0.4f;
			uIButton.height *= 0.4f;
			uIButton.transform.localPosition = new Vector3(0f, 0f, -0.1f);
			uIButton.gameObject.layer = 8;
			uIButton.Data = hashtable;
			UIListItemContainer uIListItemContainer = new GameObject("ListContainer" + weapon.name).AddComponent<UIListItemContainer>();
			uIListItemContainer.MakeChild(component2.gameObject);
			uIListItemContainer.MakeChild(uIButton.gameObject);
			favWeaponList.InsertItem(uIListItemContainer, 0, doEasing: true);
			hashtable["isWeaponInFav"] = true;
			hashtable["indexInMostRecentList"] = uIListItemContainer;
			component.Color = Color.cyan;
		}
		else if (flag)
		{
			UIListItemContainer uIListItemContainer2 = (UIListItemContainer)hashtable["indexInMostRecentList"];
			UIButton component3 = uIListItemContainer2.transform.FindChild(component.name).GetComponent<UIButton>();
			hashtable["isWeaponInFav"] = false;
			component.Color = component3.Color;
			favWeaponList.RemoveItem(uIListItemContainer2, destroy: true, doEasing: true);
		}
	}

	private void UnlockStoreItemDelegate(IUIObject obj)
	{
		string value = obj.transform.parent.name;
		object @enum = GHUtility.GetEnum(typeof(StoreItem), value);
		if (@enum != null)
		{
			StoreItem iStoreItem = (StoreItem)(int)@enum;
			StoreButtonSelected(iStoreItem);
			RefreshStore();
		}
	}

	private void CreateStoreList()
	{
		GameController instance = GameController.instance;
		Dictionary<string, StoreItemRecord> storeItemRecords = instance.StoreItemRecords;
		storeItems = new GameObject[storeItemRecords.Count];
		storeItemDisplayNames = new SpriteText[storeItemRecords.Count];
		storeItemDescriptions = new SpriteText[storeItemRecords.Count];
		foreach (string key in storeItemRecords.Keys)
		{
			StoreItemRecord storeItemRecord = storeItemRecords[key];
			string path = "Prefabs/HUD/StoreItems/Store" + storeItemRecord.storeItem.ToString() + "Prefab";
			GameObject gameObject = Resources.Load(path) as GameObject;
			if (!(gameObject != null))
			{
				continue;
			}
			GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject) as GameObject;
			storeItems[(int)storeItemRecord.storeItem] = gameObject2;
			gameObject2.name = storeItemRecord.storeItem.ToString();
			gameObject2.layer = 8;
			SpriteText component = gameObject2.transform.FindChild("price").GetComponent<SpriteText>();
			SpriteText component2 = gameObject2.transform.FindChild("displayName").GetComponent<SpriteText>();
			SpriteText component3 = gameObject2.transform.FindChild("description").GetComponent<SpriteText>();
			component2.Text = storeItemRecord.displayName[(int)instance.playerLanguage];
			component3.Text = storeItemRecord.description[(int)instance.playerLanguage];
			storeItemDisplayNames[(int)storeItemRecord.storeItem] = component2;
			storeItemDescriptions[(int)storeItemRecord.storeItem] = component3;
			UIButton component4 = gameObject2.transform.FindChild("storeItemButton").GetComponent<UIButton>();
			component4.AddValueChangedDelegate(UnlockStoreItemDelegate);
			GameObject gameObject3 = UnityEngine.Object.Instantiate(prefabObjCheckBox) as GameObject;
			gameObject3.name = "checkMark";
			gameObject3.transform.position = component.transform.position;
			gameObject3.transform.position += new Vector3(-0.18f, -0.08f, 0f);
			gameObject3.transform.parent = gameObject2.transform;
			gameObject3.renderer.enabled = false;
			component.Text = string.Empty;
			int storeItemPurchaseCount = instance.GetStoreItemPurchaseCount(storeItemRecord.storeItem);
			if ((!storeItemRecord.isConsumable && storeItemPurchaseCount > 0) || (storeItemRecord.costCoins == -1f && storeItemRecord.costRealMoney == -1f))
			{
				gameObject3.renderer.enabled = true;
			}
			else if (storeItemRecord.costCoins > 0f)
			{
				component.Text = storeItemRecord.costCoins.ToString();
				GameObject gameObject4 = UnityEngine.Object.Instantiate(prefabCoinIcon) as GameObject;
				gameObject4.name = "coinIcon";
				float width = component.GetWidth(component.Text);
				float x = component.transform.position.x - width - 0.12f;
				float y = component.transform.position.y - 0.08f;
				gameObject4.transform.position = new Vector3(x, y, 0f);
				gameObject4.transform.parent = gameObject2.transform;
			}
			else if (storeItemRecord.costRealMoney > 0f && (storeItemRecord.storeItem == StoreItem.Coin1 || storeItemRecord.storeItem == StoreItem.Coin2 || storeItemRecord.storeItem == StoreItem.Coin3 || storeItemRecord.storeItem == StoreItem.Coin4 || storeItemRecord.storeItem == StoreItem.Diamond1 || storeItemRecord.storeItem == StoreItem.Diamond2 || storeItemRecord.storeItem == StoreItem.Diamond3 || storeItemRecord.storeItem == StoreItem.Diamond4))
			{
				component.Text = "$" + storeItemRecord.costRealMoney;
			}
			else if (storeItemRecord.costRealMoney > 0f)
			{
				component.Text = storeItemRecord.costRealMoney.ToString();
				GameObject gameObject5 = UnityEngine.Object.Instantiate(prefabDiamondIcon) as GameObject;
				gameObject5.name = "diamondIcon";
				float width2 = component.GetWidth(component.Text);
				float x2 = component.transform.position.x - width2 - 0.15f;
				float y2 = component.transform.position.y - 0.08f;
				gameObject5.transform.position = new Vector3(x2, y2, 0f);
				gameObject5.transform.parent = gameObject2.transform;
			}
			bool flag = true;
			if (storeItemRecord.storeItem == StoreItem.Revive)
			{
				storeItemRevive = gameObject2;
				UpdateHeartPrice();
			}
			if ((storeItemRecord.storeItem == StoreItem.FreeDiamonds || storeItemRecord.storeItem == StoreItem.BossVampireJoe || storeItemRecord.storeItem == StoreItem.BossAmber || storeItemRecord.storeItem == StoreItem.BossDmitry || storeItemRecord.storeItem == StoreItem.DoubleIncome || storeItemRecord.storeItem == StoreItem.Diamond1 || storeItemRecord.storeItem == StoreItem.Diamond2 || storeItemRecord.storeItem == StoreItem.Diamond3 || storeItemRecord.storeItem == StoreItem.Diamond4) && !instance.CanShowDiamonds())
			{
				flag = false;
				gameObject2.transform.localPosition = new Vector3(1000f, gameObject2.transform.localPosition.y, gameObject2.transform.localPosition.z);
			}
			if (storeItemRecord.storeItem == StoreItem.OfficeDmitry)
			{
				int storeItemPurchaseCount2 = instance.GetStoreItemPurchaseCount(StoreItem.BossDmitry);
				if (storeItemPurchaseCount2 <= 0)
				{
					flag = false;
					gameObject2.transform.localPosition = new Vector3(1000f, gameObject2.transform.localPosition.y, gameObject2.transform.localPosition.z);
				}
			}
			if (storeItemRecord.storeItem == StoreItem.OfficeAmber || storeItemRecord.storeItem == StoreItem.OfficeAmberModern)
			{
				int storeItemPurchaseCount3 = instance.GetStoreItemPurchaseCount(StoreItem.BossAmber);
				if (storeItemPurchaseCount3 <= 0)
				{
					flag = false;
					gameObject2.transform.localPosition = new Vector3(1000f, gameObject2.transform.localPosition.y, gameObject2.transform.localPosition.z);
				}
			}
			if (storeItemRecord.storeItem == StoreItem.BossOfficeJerk)
			{
				bool isOfficeJerkAvailable = instance.saveFile.isOfficeJerkAvailable;
				isOfficeJerkAdded = true;
				if (!isOfficeJerkAvailable)
				{
					isOfficeJerkAdded = false;
					flag = false;
					gameObject2.transform.localPosition = new Vector3(1000f, gameObject2.transform.localPosition.y, gameObject2.transform.localPosition.z);
				}
			}
			if (flag)
			{
				storeList[storeItemRecord.storeCategory].AddItem(gameObject2);
				gameObject2.transform.localPosition = new Vector3(-0.08f, gameObject2.transform.localPosition.y, gameObject2.transform.localPosition.z);
			}
		}
	}

	private StoreItem GetStoreItemByCostumeType(CostumeType iCostumeType)
	{
		object @enum = GHUtility.GetEnum(typeof(StoreItem), iCostumeType.ToString());
		if (@enum != null)
		{
			return (StoreItem)(int)@enum;
		}
		return StoreItem.BossJoe;
	}

	private CostumeType GetCostumeTypeByStoreItem(StoreItem iStoreItem)
	{
		object @enum = GHUtility.GetEnum(typeof(CostumeType), iStoreItem.ToString());
		if (@enum != null)
		{
			return (CostumeType)(int)@enum;
		}
		return CostumeType.BossJoe;
	}

	private void SelectBoss(StoreItem iStoreItem)
	{
		GameController instance = GameController.instance;
		bool flag = false;
		if (instance.GetStoreItemPurchaseCount(iStoreItem) > 0)
		{
			if (GetStoreItemByCostumeType(instance.currentBossRef.costumeType) != iStoreItem)
			{
				instance.LogFlurryEvent("FLURRY_EVENT_BOSS_SELECTED_" + iStoreItem);
				new MessageSpawnBoss(GetCostumeTypeByStoreItem(iStoreItem), Vector3.zero);
				CloseMenu();
			}
			return;
		}
		Dictionary<string, StoreItemRecord> storeItemRecords = instance.StoreItemRecords;
		float num = storeItemRecords[iStoreItem.ToString()].costRealMoney;
		float num2 = storeItemRecords[iStoreItem.ToString()].costCoins;
		if (num > -1f)
		{
			if (instance.GetOnSalePercentage(iStoreItem) >= 1f)
			{
				num = (int)(num - instance.GetOnSalePercentage(iStoreItem) * 0.01f * num);
			}
			AddDiamond(0f - num);
			flag = true;
		}
		else if (num2 > -1f)
		{
			if (instance.GetOnSalePercentage(iStoreItem) >= 1f)
			{
				num2 = (int)(num2 - instance.GetOnSalePercentage(iStoreItem) * 0.01f * num2);
			}
			AddCash(0f - num2);
			flag = true;
		}
		else
		{
			Debug.Log("asking gc to make purchase...");
		}
		if (flag)
		{
			instance.LogFlurryEvent("FLURRY_EVENT_BOSS_PURCHASED_" + iStoreItem);
			switch (iStoreItem)
			{
			case StoreItem.BossAmber:
				InsertStoreItem(StoreCategory.Office, StoreItem.OfficeAmber);
				InsertStoreItem(StoreCategory.Office, StoreItem.OfficeAmberModern);
				new MessageChangeOffice(StoreItem.OfficeAmber);
				new MessageSpawnBoss(CostumeType.BossAmber, GHConst.BOSS_SPAWN_POS);
				instance.IncrementStoreItemPurchaseCount(StoreItem.BossAmber);
				instance.IncrementStoreItemPurchaseCount(StoreItem.OfficeAmber);
				RemoveNewIconForStoreItem(storeItemRecords[iStoreItem.ToString()]);
				instance.NewUnlockedStoreItems[15] = true;
				instance.NewUnlockedStoreItems[17] = true;
				break;
			case StoreItem.BossDmitry:
				InsertStoreItem(StoreCategory.Office, StoreItem.OfficeDmitry);
				new MessageChangeOffice(StoreItem.OfficeDmitry);
				new MessageSpawnBoss(CostumeType.BossDmitry, GHConst.BOSS_SPAWN_POS);
				instance.IncrementStoreItemPurchaseCount(StoreItem.BossDmitry);
				instance.IncrementStoreItemPurchaseCount(StoreItem.OfficeDmitry);
				RemoveNewIconForStoreItem(storeItemRecords[iStoreItem.ToString()]);
				instance.NewUnlockedStoreItems[12] = true;
				break;
			default:
				instance.IncrementStoreItemPurchaseCount(iStoreItem);
				RemoveNewIconForStoreItem(storeItemRecords[iStoreItem.ToString()]);
				instance.NewUnlockedStoreItems[(int)iStoreItem] = true;
				break;
			}
			GHUtility.PlaySound(Sound.SoundPurchase);
			UpdateNewUnlockedStoreItems();
			instance.saveGame();
			if (instance.saveFile.totalBossOwned == 2)
			{
				instance.LogFlurryEvent("FLURRY_EVENT_FIRST_BOSS_PURCHASE");
			}
			instance.LogFlurryEvent("FLURRY_EVENT_BOSS_PURCHASE");
		}
	}

	private void SelectOffice(StoreItem iStoreItem)
	{
		Debug.Log("store item:" + iStoreItem);
		GameController instance = GameController.instance;
		bool flag = false;
		if (instance.GetStoreItemPurchaseCount(iStoreItem) > 0)
		{
			if (GetStoreItemByCostumeType(instance.currentBossRef.costumeType) != iStoreItem)
			{
				new MessageChangeOffice(iStoreItem);
				CloseMenu();
				instance.LogFlurryEvent("FLURRY_EVENT_OFFICE_SELECTED_" + iStoreItem);
			}
			return;
		}
		Dictionary<string, StoreItemRecord> storeItemRecords = GameController.instance.StoreItemRecords;
		float num = storeItemRecords[iStoreItem.ToString()].costRealMoney;
		float num2 = storeItemRecords[iStoreItem.ToString()].costCoins;
		if (num > -1f)
		{
			if (instance.GetOnSalePercentage(iStoreItem) >= 1f)
			{
				num = (int)(num - instance.GetOnSalePercentage(iStoreItem) * 0.01f * num);
			}
			AddDiamond(0f - num);
			flag = true;
		}
		else if (num2 > -1f)
		{
			if (instance.GetOnSalePercentage(iStoreItem) >= 1f)
			{
				num2 = (int)(num2 - instance.GetOnSalePercentage(iStoreItem) * 0.01f * num2);
			}
			AddCash(0f - num2);
			flag = true;
		}
		else
		{
			Debug.Log("asking gc to make purchase...");
			IABAndroid.purchaseProduct("Product id");
		}
		if (flag)
		{
			instance.LogFlurryEvent("FLURRY_EVENT_OFFICE_PURCHASED_" + iStoreItem);
			instance.IncrementStoreItemPurchaseCount(iStoreItem);
			GHUtility.PlaySound(Sound.SoundPurchase);
			RemoveNewIconForStoreItem(storeItemRecords[iStoreItem.ToString()]);
			instance.NewUnlockedStoreItems[(int)iStoreItem] = true;
			UpdateNewUnlockedStoreItems();
			instance.saveGame();
			instance.LogFlurryEvent("FLURRY_EVENT_ROOM_PURCHASE");
			if (instance.saveFile.totalRoomOwned == 2)
			{
				instance.LogFlurryEvent("FLURRY_EVENT_FIRST_ROOM_PURCHASE");
			}
		}
	}

	private void JumpToStore()
	{
		GameController.instance.CurrentStoreCategory = StoreCategory.Coin;
		UnselectMenuCategory();
		storeMenuButton.SetState(1);
		storeMenuPanel.transform.localPosition = ZERO_VECTOR;
		BringInStoreCategoryCoin();
	}

	private void CheckIfNeedToBringUpCoinCategory()
	{
		bool flag = false;
		if (notEnoughCoinCount == 0)
		{
			StartCoroutine("ResetNotEnoughCoinCount");
		}
		else if (notEnoughCoinCount >= GameController.instance.saveFile.currentNotEnoughCoinThreshold - 1)
		{
			flag = true;
			JumpToStore();
		}
		if (flag)
		{
			StopCoroutine("ResetNotEnoughCoinCount");
			notEnoughCoinCount = 0;
			GameController.instance.saveFile.currentNotEnoughCoinThreshold++;
		}
		else
		{
			notEnoughCoinCount++;
		}
	}

	private IEnumerator ResetNotEnoughCoinCount()
	{
		yield return new WaitForSeconds(10f);
		notEnoughCoinCount = 0;
	}

	private void UpdateHeartPrice()
	{
		Transform transform = storeItemRevive.transform.FindChild("price");
		if (transform != null)
		{
			SpriteText component = transform.gameObject.GetComponent<SpriteText>();
			component.Text = GameController.instance.GetCurrentHeartPrice().ToString();
		}
	}

	private void StoreButtonSelected(StoreItem iStoreItem)
	{
		MonoBehaviour.print("A: store item selected:" + iStoreItem);
		string publicKey = "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA3oASz67vXeW6IdVHDz+cm8yq+yOLQvjXstJ/0kyR96gbZaJottQ3LZfhDg6JcPHPg0L2wHsZf7ZJgLwr1uTieUW0Ef2sRgtiOsA8dlzOgYHkbEcdJmLtz+8J3GhGDFQERmoBVErf0UmIB8X5OIOPK/WvQgrgVWsB+eDzJMlkxyMO/A94M2MjBnTYf3+eRhkpt3bkn92AbsvEIO8DHHRdGni9pqVhg9NJQAkSmq0q1C0+j+873uGcszi43BL9KVNCIAP8j45HE/eqyGPFxKSsQ9G5xEfyZebBpp71hoyKKsJwudxY2I8CNPw4tLmNDA7ZLxox4DaEObubSKY7iwTvdwIDAQAB";
		IABAndroid.init(publicKey);
		GameController instance = GameController.instance;
		Dictionary<string, StoreItemRecord> storeItemRecords = GameController.instance.StoreItemRecords;
		int storeItemPurchaseCount = instance.GetStoreItemPurchaseCount(iStoreItem);
		float num = storeItemRecords[iStoreItem.ToString()].costRealMoney;
		float num2 = storeItemRecords[iStoreItem.ToString()].costCoins;
		if (num > -1f && instance.GetOnSalePercentage(iStoreItem) >= 1f)
		{
			num = (int)(num - instance.GetOnSalePercentage(iStoreItem) * 0.01f * num);
		}
		if (instance.GetOnSalePercentage(iStoreItem) >= 1f)
		{
			num2 = (int)(num2 - instance.GetOnSalePercentage(iStoreItem) * 0.01f * num2);
		}
		if (iStoreItem != StoreItem.Coin1 && iStoreItem != StoreItem.Coin2 && iStoreItem != StoreItem.Coin3 && iStoreItem != StoreItem.Coin4 && iStoreItem != StoreItem.Diamond1 && iStoreItem != StoreItem.Diamond2 && iStoreItem != StoreItem.Diamond3 && iStoreItem != StoreItem.Diamond4)
		{
			if (storeItemPurchaseCount <= 0 && num > -1f && num > instance.Diamonds)
			{
				new MessageMakeBossTalk(BossText.NeedMoreCash, BossSound.None, BossExpression.Laugh);
				GHUtility.PlaySound(Sound.soundFail);
				return;
			}
			if (storeItemPurchaseCount <= 0 && num <= -1f && num2 > instance.Coins)
			{
				new MessageMakeBossTalk(BossText.NeedMoreCash, BossSound.None, BossExpression.Laugh);
				GHUtility.PlaySound(Sound.soundFail);
				return;
			}
		}
		switch (iStoreItem)
		{
		case StoreItem.BossJoe:
		case StoreItem.BossDavid:
		case StoreItem.BossDmitry:
		case StoreItem.BossRosenberg:
		case StoreItem.BossAmber:
		case StoreItem.BossHeather:
		case StoreItem.BossJin:
		case StoreItem.BossVampireJoe:
		case StoreItem.BossOfficeJerk:
		case StoreItem.BossSantaJoe:
			SelectBoss(iStoreItem);
			break;
		case StoreItem.FreeCoins:
			if (!GameController.instance.HasInternet())
			{
				GHUtility.AlertPanel("\n" + GameController.instance.GetLocalizedString(42), GameController.instance.GetLocalizedString(41));
				GHUtility.PlaySound(Sound.soundFail);
				break;
			}
			if (instance.GetFreeCoinsTaskCount() >= GHConst.FREE_COIN_TASK_COUNT - 3)
			{
				instance.ShowFreeCoinsTasks(showOnlyTask: true);
			}
			else
			{
				instance.ShowFreeCoinsTasks(showOnlyTask: false);
			}
			instance.saveFile.freeCoinPressCount++;
			if (instance.saveFile.freeCoinPressCount == 1)
			{
				instance.LogFlurryEvent("FLURRY_EVENT_FIRST_FREE_COIN_CLICK");
			}
			instance.LogFlurryEvent("FLURRY_EVENT_FREE_COINS_CLICKED");
			break;
		case StoreItem.FreeDiamonds:
			if (!GameController.instance.HasInternet())
			{
				GHUtility.AlertPanel("\n" + GameController.instance.GetLocalizedString(42), GameController.instance.GetLocalizedString(41));
				GHUtility.PlaySound(Sound.soundFail);
				break;
			}
			instance.ShowFreeDiamondsTasks();
			instance.saveFile.freeDiamondPressCount++;
			if (instance.saveFile.freeDiamondPressCount == 1)
			{
				instance.LogFlurryEvent("FLURRY_EVENT_FIRST_FREE_DIAMOND_CLICK");
			}
			instance.LogFlurryEvent("FLURRY_EVENT_FREE_DIAMOND_CLICKED");
			break;
		case StoreItem.DoubleIncome:
			if (instance.GetStoreItemPurchaseCount(iStoreItem) <= 0)
			{
				AddDiamond(0f - num);
				instance.IncrementStoreItemPurchaseCount(StoreItem.DoubleIncome);
				GHUtility.PlaySound(Sound.SoundPurchase);
			}
			break;
		case StoreItem.Revive:
		{
			float num3 = instance.GetCurrentHeartPrice();
			if (instance.Coins >= num3)
			{
				GHUtility.PlaySound(Sound.soundButtonClick1);
				new MessageAddCash(-1f * num3);
				AddHeart(3);
				GameController.instance.IncrementStoreItemPurchaseCount(iStoreItem);
				GHUtility.PlaySound(Sound.SoundPurchase);
				UpdateHeartPrice();
			}
			else
			{
				new MessageMakeBossTalk(BossText.NeedMoreCash, BossSound.None, BossExpression.Laugh);
				GHUtility.PlaySound(Sound.soundFail);
			}
			break;
		}
		case StoreItem.OfficeJoe:
		case StoreItem.OfficeDmitry:
		case StoreItem.OfficeDavid:
		case StoreItem.OfficeRosenberg:
		case StoreItem.OfficeAmber:
		case StoreItem.OfficeAmberModern:
			SelectOffice(iStoreItem);
			break;
		case StoreItem.Coin1:
		case StoreItem.Coin2:
		case StoreItem.Coin3:
		case StoreItem.Coin4:
		case StoreItem.Diamond1:
		case StoreItem.Diamond2:
		case StoreItem.Diamond3:
		case StoreItem.Diamond4:
			if (!GameController.instance.HasInternet() && !GameController.instance.isSuperMode)
			{
				GHUtility.AlertPanel("\n" + GameController.instance.GetLocalizedString(42), GameController.instance.GetLocalizedString(41));
				GHUtility.PlaySound(Sound.soundFail);
				break;
			}
			MonoBehaviour.print("Item to Purchase" + iStoreItem);
			if (iStoreItem.ToString().Equals("Coin1"))
			{
				IABAndroid.purchaseProduct("com.gamehivecorp.kicktheboss.android.coins1");
			}
			else if (iStoreItem.ToString().Equals("Coin2"))
			{
				IABAndroid.purchaseProduct("com.gamehivecorp.kicktheboss.android.coins2");
				MonoBehaviour.print("Inside coin2");
			}
			else if (iStoreItem.ToString().Equals("Coin3"))
			{
				IABAndroid.purchaseProduct("com.gamehivecorp.kicktheboss.android.coins3");
			}
			else if (iStoreItem.ToString().Equals("Coin4"))
			{
				IABAndroid.purchaseProduct("com.gamehivecorp.kicktheboss.android.coins4");
			}
			else if (iStoreItem.ToString().Equals("Diamond1"))
			{
				IABAndroid.purchaseProduct("com.gamehivecorp.kicktheboss.android.diamonds1");
			}
			else if (iStoreItem.ToString().Equals("Diamond2"))
			{
				IABAndroid.purchaseProduct("com.gamehivecorp.kicktheboss.android.diamonds2");
			}
			else if (iStoreItem.ToString().Equals("Diamond3"))
			{
				IABAndroid.purchaseProduct("com.gamehivecorp.kicktheboss.android.diamonds3");
			}
			else if (iStoreItem.ToString().Equals("Diamond4"))
			{
				IABAndroid.purchaseProduct("com.gamehivecorp.kicktheboss.android.diamonds4");
			}
			else
			{
				MonoBehaviour.print("Purchase Item not Selected");
			}
			break;
		}
		bool isConsumable = instance.StoreItemRecords[iStoreItem.ToString()].isConsumable;
		if (instance.isSalesOn && storeItemPurchaseCount <= 0 && !isConsumable)
		{
			MonoBehaviour.print("A: purchaseCount:" + storeItemPurchaseCount + "   isCousn:" + isConsumable);
		}
		else if (instance.isSalesOn && isConsumable)
		{
			MonoBehaviour.print("B: purchaseCount:" + storeItemPurchaseCount + "   isCousn:" + isConsumable);
		}
		else if (storeItemPurchaseCount >= 1 && !isConsumable)
		{
			MonoBehaviour.print("C: purchaseCount:" + storeItemPurchaseCount + "   isCousn:" + isConsumable);
			instance.NewUnlockedStoreItems[(int)iStoreItem] = true;
			RemoveNewIconForStoreItem(storeItemRecords[iStoreItem.ToString()]);
			instance.NewUnlockedStoreItems[(int)iStoreItem] = false;
		}
		else if (storeItemPurchaseCount >= 1)
		{
			MonoBehaviour.print("D: purchaseCount:" + storeItemPurchaseCount + "   isCousn:" + isConsumable);
		}
	}

	private void InsertStoreItem(StoreCategory iCategory, StoreItem iStoreItem, int iPos)
	{
		GameObject gameObject = storeItems[(int)iStoreItem];
		if (gameObject != null)
		{
			IUIListObject item = (IUIListObject)gameObject.GetComponent(typeof(IUIListObject));
			storeList[iCategory].InsertItem(item, iPos);
			gameObject.transform.localPosition = new Vector3(-0.08f, gameObject.transform.localPosition.y, gameObject.transform.localPosition.z);
			Debug.Log("inserted:" + iStoreItem);
		}
	}

	private void InsertStoreItem(StoreCategory iCategory, StoreItem iStoreItem)
	{
		GameObject gameObject = storeItems[(int)iStoreItem];
		if (gameObject != null)
		{
			storeList[iCategory].AddItem(gameObject);
			gameObject.transform.localPosition = new Vector3(-0.08f, gameObject.transform.localPosition.y, gameObject.transform.localPosition.z);
			Debug.Log("inserted:" + iStoreItem);
		}
	}

	private void UpdateIAPPrices()
	{
		SaveFile saveFile = GameController.instance.saveFile;
		for (int i = 0; i < saveFile.savedIAPPrice.Length; i++)
		{
		}
	}

	private void RefreshStore()
	{
		UpdateIAPPrices();
		UpdateNewUnlockedWeapons();
		UpdateNewUnlockedStoreItems();
		UpdateDiamondItems();
		UpdateOnSaleGUI();
		GameController instance = GameController.instance;
		Dictionary<WeaponType, WeaponInfo> weaponInfo = instance.WeaponInfo;
		Dictionary<string, StoreItemRecord> storeItemRecords = instance.StoreItemRecords;
		foreach (string key in storeItemRecords.Keys)
		{
			StoreItemRecord storeItemRecord = storeItemRecords[key];
			GameObject gameObject = storeItems[(int)storeItemRecord.storeItem];
			if (gameObject == null)
			{
				continue;
			}
			int storeItemPurchaseCount = instance.GetStoreItemPurchaseCount(storeItemRecord.storeItem);
			if (!storeItemRecord.isConsumable && storeItemPurchaseCount > 0)
			{
				SpriteText component = gameObject.transform.FindChild("price").GetComponent<SpriteText>();
				component.Text = string.Empty;
				GameObject gameObject2 = gameObject.transform.FindChild("checkMark").gameObject;
				gameObject2.renderer.enabled = true;
				Transform transform = gameObject.transform.FindChild("coinIcon");
				if (transform != null)
				{
					UnityEngine.Object.DestroyObject(transform.gameObject);
				}
				Transform transform2 = gameObject.transform.FindChild("diamondIcon");
				if (transform2 != null)
				{
					UnityEngine.Object.DestroyObject(transform2.gameObject);
				}
			}
		}
		bool flag = true;
		if (instance.OnSaleWeaponPercentage != null)
		{
			foreach (WeaponType key2 in instance.OnSaleWeaponPercentage.Keys)
			{
				if (weaponInfo[key2].CurrentLevel < 0)
				{
					flag = false;
					break;
				}
			}
		}
		if (instance.OnSaleStoreItemPercentage != null)
		{
			foreach (StoreItem key3 in instance.OnSaleStoreItemPercentage.Keys)
			{
				if (instance.GetStoreItemPurchaseCount(key3) <= 0)
				{
					flag = false;
					break;
				}
			}
		}
		if (flag)
		{
			GHUtility.MoveTo(saleCounterGO, SALE_COUNTER_CLOSED, 0.5f);
		}
	}

	private void UpdateOnSaleGUI()
	{
		GameController instance = GameController.instance;
		if (!isMenuOpened)
		{
			return;
		}
		if (instance.isSalesOn)
		{
			if (!isHUDSalesGUIOn)
			{
				InsertSaleIcons();
				GHUtility.MoveTo(saleCounterGO, SALE_COUNTER_OPENED, 0.5f);
			}
			StopCoroutine("UpdateSalesCountDown");
			StartCoroutine("UpdateSalesCountDown");
		}
		else if (isHUDSalesGUIOn)
		{
			RemoveSaleIcons();
			GHUtility.MoveTo(saleCounterGO, SALE_COUNTER_CLOSED, 0.5f);
		}
	}

	private void InsertSaleIcons()
	{
		GameController instance = GameController.instance;
		isHUDSalesGUIOn = true;
		if (instance.OnSaleWeaponPercentage == null || instance.OnSaleStoreItemPercentage == null)
		{
			Debug.LogError("gc.OnSaleWeaponPercentage or gc.OnSaleStoreItemPercentage is null");
			return;
		}
		foreach (WeaponType key in instance.OnSaleWeaponPercentage.Keys)
		{
			if (instance.GetOnSalePercentage(key) >= 1f)
			{
				AddNewWeaponIcon(key, iIsNewIcon: false);
				UpdateToSalePrice(key);
			}
		}
		foreach (StoreItem key2 in instance.OnSaleStoreItemPercentage.Keys)
		{
			if (instance.StoreItemRecords.ContainsKey(key2.ToString()))
			{
				StoreItemRecord storeItemRecord = instance.StoreItemRecords[key2.ToString()];
				if (instance.GetStoreItemPurchaseCount(key2) <= 0 && !storeItemRecord.isConsumable && instance.GetOnSalePercentage(key2) >= 1f)
				{
					MonoBehaviour.print(string.Concat(key2, " is ON SALE! "));
					AddNewStoreIcon(key2, iIsNewIcon: false);
					UpdateToSalePrice(key2);
				}
				else if (storeItemRecord.isConsumable && instance.GetOnSalePercentage(key2) >= 1f)
				{
					MonoBehaviour.print(string.Concat(key2, " is ON SALE! "));
					AddNewStoreIcon(key2, iIsNewIcon: false);
					UpdateToSalePrice(key2);
				}
			}
		}
	}

	private void RemoveSaleIcons()
	{
		GameController instance = GameController.instance;
		isHUDSalesGUIOn = false;
		if (instance.OnSaleWeaponPercentage == null || instance.OnSaleStoreItemPercentage == null)
		{
			Debug.LogError("gc.OnSaleWeaponPercentage or gc.OnSaleStoreItemPercentage is null");
			return;
		}
		foreach (WeaponType key in instance.OnSaleWeaponPercentage.Keys)
		{
			if (instance.WeaponInfo.ContainsKey(key))
			{
				RemoveSalePrice(key);
				instance.NewUnlockedWeapons[(int)key] = true;
				RemoveNewIconForWeapon(instance.WeaponInfo[key]);
				instance.NewUnlockedWeapons[(int)key] = false;
			}
		}
		foreach (StoreItem key2 in instance.OnSaleStoreItemPercentage.Keys)
		{
			if (instance.StoreItemRecords.ContainsKey(key2.ToString()))
			{
				RemoveSalePrice(key2);
				instance.NewUnlockedStoreItems[(int)key2] = true;
				RemoveNewIconForStoreItem(instance.StoreItemRecords[key2.ToString()]);
				instance.NewUnlockedStoreItems[(int)key2] = false;
			}
		}
	}

	private IEnumerator UpdateSalesCountDown()
	{
		do
		{
			TimeSpan salesTimesLeft = GameController.instance.GetSalesTimeLeft();
			if (salesTimesLeft < TimeSpan.Zero)
			{
				UpdateOnSaleGUI();
				break;
			}
			string day = string.Empty;
			if (salesTimesLeft.Days == 1)
			{
				day = "1 day ";
			}
			else if (salesTimesLeft.Days > 1)
			{
				day = salesTimesLeft.Days + " days ";
			}
			string hour = $"{salesTimesLeft.Hours:00}";
			string minute = $"{salesTimesLeft.Minutes:00}";
			string second = $"{salesTimesLeft.Seconds:00}";
			saleCountDown.Text = day + hour + ":" + minute + ":" + second;
			yield return new WaitForSeconds(1f);
		}
		while (isMenuOpened);
	}

	private void UpdateNewUnlockedWeapons()
	{
		GameController instance = GameController.instance;
		bool[] newUnlockedWeapons = instance.NewUnlockedWeapons;
		for (int i = 0; i < newUnlockedWeapons.Length; i++)
		{
			if (newUnlockedWeapons[i])
			{
				AddNewWeaponIcon((WeaponType)i, iIsNewIcon: true);
			}
		}
	}

	private void UpdateNewUnlockedStoreItems()
	{
		GameController instance = GameController.instance;
		bool[] newUnlockedStoreItems = instance.NewUnlockedStoreItems;
		for (int i = 0; i < newUnlockedStoreItems.Length; i++)
		{
			if (newUnlockedStoreItems[i])
			{
				AddNewStoreIcon((StoreItem)i, iIsNewIcon: true);
			}
		}
	}

	private void UpdateDiamondItems()
	{
		if (!GameController.instance.CanShowDiamonds() || isHUDDiamondItemsOn)
		{
			return;
		}
		isHUDDiamondItemsOn = true;
		InsertStoreItem(StoreCategory.Coin, StoreItem.FreeDiamonds, 0);
		InsertStoreItem(StoreCategory.Coin, StoreItem.DoubleIncome, 2);
		InsertStoreItem(StoreCategory.Coin, StoreItem.Diamond1);
		InsertStoreItem(StoreCategory.Coin, StoreItem.Diamond2);
		InsertStoreItem(StoreCategory.Coin, StoreItem.Diamond3);
		InsertStoreItem(StoreCategory.Coin, StoreItem.Diamond4);
		InsertStoreItem(StoreCategory.Boss, StoreItem.BossVampireJoe, 2);
		InsertStoreItem(StoreCategory.Boss, StoreItem.BossDmitry);
		InsertStoreItem(StoreCategory.Boss, StoreItem.BossAmber);
		foreach (WeaponType key in GameController.instance.WeaponInfo.Keys)
		{
			WeaponInfo weaponInfo = GameController.instance.WeaponInfo[key];
			if (weaponInfo.CostRealMoney > -1f)
			{
				UnlockDiamondWeapon(key);
			}
		}
	}

	private void UpdateToSalePrice(WeaponType iWeaponType)
	{
		GameController instance = GameController.instance;
		GameObject gameObject = weapons[(int)iWeaponType];
		if (!(gameObject != null))
		{
			return;
		}
		Transform transform = gameObject.transform.parent.FindChild("cost" + gameObject.name);
		if (transform != null)
		{
			SpriteText component = transform.GetComponent<SpriteText>();
			WeaponInfo weaponInfo = instance.WeaponInfo[iWeaponType];
			float num = weaponInfo.CostCoin[0];
			if (weaponInfo.CostRealMoney > -1f)
			{
				num = weaponInfo.CostRealMoney;
			}
			else if (weaponInfo.CurrentLevel > 0 && weaponInfo.CurrentLevel < weaponInfo.CostCoin.Length)
			{
				num = weaponInfo.CostCoin[weaponInfo.CurrentLevel];
			}
			component.Text = ((int)(num - instance.GetOnSalePercentage(iWeaponType) * 0.01f * num)).ToString();
		}
	}

	private void UpdateToSalePrice(StoreItem iStoreItem)
	{
		GameController instance = GameController.instance;
		GameObject gameObject = storeItems[(int)iStoreItem];
		if (!(gameObject != null))
		{
			return;
		}
		Transform transform = gameObject.transform.FindChild("price");
		if (transform != null)
		{
			SpriteText component = transform.GetComponent<SpriteText>();
			StoreItemRecord storeItemRecord = instance.StoreItemRecords[iStoreItem.ToString()];
			float num = storeItemRecord.costCoins;
			if (storeItemRecord.costRealMoney > -1f)
			{
				num = storeItemRecord.costRealMoney;
			}
			component.Text = (num - instance.OnSaleStoreItemPercentage[iStoreItem] * 0.01f * num).ToString();
		}
	}

	private void RemoveSalePrice(WeaponType iWeaponType)
	{
		GameController instance = GameController.instance;
		GameObject gameObject = weapons[(int)iWeaponType];
		if ((instance.WeaponInfo.ContainsKey(iWeaponType) && instance.WeaponInfo[iWeaponType].CurrentLevel >= 0) || !(gameObject != null))
		{
			return;
		}
		Transform transform = gameObject.transform.parent.FindChild("cost" + gameObject.name);
		if (transform != null)
		{
			WeaponInfo weaponInfo = instance.WeaponInfo[iWeaponType];
			float num = weaponInfo.CostCoin[0];
			if (weaponInfo.CostRealMoney > -1f)
			{
				num = weaponInfo.CostRealMoney;
			}
			else if (weaponInfo.CurrentLevel > 0 && weaponInfo.CurrentLevel < weaponInfo.CostCoin.Length)
			{
				num = weaponInfo.CostCoin[weaponInfo.CurrentLevel];
			}
			SpriteText component = transform.GetComponent<SpriteText>();
			component.Text = num.ToString();
		}
	}

	private void RemoveSalePrice(StoreItem iStoreItem)
	{
		GameController instance = GameController.instance;
		GameObject gameObject = storeItems[(int)iStoreItem];
		if ((instance.StoreItemRecords.ContainsKey(iStoreItem.ToString()) && !instance.StoreItemRecords[iStoreItem.ToString()].isConsumable && instance.GetStoreItemPurchaseCount(iStoreItem) > 0) || !(gameObject != null))
		{
			return;
		}
		Transform transform = gameObject.transform.FindChild("price");
		if (transform != null)
		{
			StoreItemRecord storeItemRecord = instance.StoreItemRecords[iStoreItem.ToString()];
			float num = storeItemRecord.costCoins;
			if (storeItemRecord.costRealMoney > -1f)
			{
				num = storeItemRecord.costRealMoney;
			}
			SpriteText component = transform.GetComponent<SpriteText>();
			component.Text = num.ToString();
		}
	}

	private void AddNewWeaponIcon(WeaponType iWeaponType, bool iIsNewIcon)
	{
		AddNewWeaponIcon(iWeaponType, iIsNewIcon, iNewForCategory: true, iNewForTab: true);
	}

	private void AddNewWeaponIcon(WeaponType iWeaponType, bool iIsNewIcon, bool iNewForCategory, bool iNewForTab)
	{
		if (prefabNewIcon == null)
		{
			Debug.LogWarning("prefabNewIcon is null. NewIcon not found");
			return;
		}
		GameController instance = GameController.instance;
		WeaponInfo weaponInfo = instance.WeaponInfo[iWeaponType];
		float z = 0.015f;
		GameObject original;
		string iChildName;
		if (!iIsNewIcon)
		{
			original = prefabSaleIcon;
			iChildName = "SaleIcon";
		}
		else
		{
			original = prefabNewIcon;
			iChildName = "NewIcon";
			z = 0.01f;
		}
		if (!DoesChildExist(weapons[(int)iWeaponType], iChildName))
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(original) as GameObject;
			gameObject.name = iChildName;
			gameObject.transform.parent = weapons[(int)iWeaponType].transform;
			gameObject.transform.localPosition = new Vector3(0.02f, 0.03f, z);
		}
		if (iNewForCategory)
		{
			WeaponCategory weaponCategory = weaponInfo.WeaponCategory;
			GameObject gameObject2 = null;
			if (weaponCategory == WeaponCategory.Office && !DoesChildExist(categoryOfficeButton.gameObject, iChildName))
			{
				gameObject2 = UnityEngine.Object.Instantiate(prefabExclamationIcon) as GameObject;
				gameObject2.transform.parent = categoryOfficeButton.transform;
			}
			else if (weaponCategory == WeaponCategory.Knife && !DoesChildExist(categoryKnifeButton.gameObject, iChildName))
			{
				gameObject2 = UnityEngine.Object.Instantiate(prefabExclamationIcon) as GameObject;
				gameObject2.transform.parent = categoryKnifeButton.transform;
			}
			else if (weaponCategory == WeaponCategory.Gun && !DoesChildExist(categoryGunButton.gameObject, iChildName))
			{
				gameObject2 = UnityEngine.Object.Instantiate(prefabExclamationIcon) as GameObject;
				gameObject2.transform.parent = categoryGunButton.transform;
			}
			else if (weaponCategory == WeaponCategory.Food && !DoesChildExist(categoryFoodButton.gameObject, iChildName))
			{
				gameObject2 = UnityEngine.Object.Instantiate(prefabExclamationIcon) as GameObject;
				gameObject2.transform.parent = categoryFoodButton.transform;
			}
			else if (weaponCategory == WeaponCategory.Misc && !DoesChildExist(categoryMiscButton.gameObject, iChildName))
			{
				gameObject2 = UnityEngine.Object.Instantiate(prefabExclamationIcon) as GameObject;
				gameObject2.transform.parent = categoryMiscButton.transform;
			}
			if (gameObject2 != null)
			{
				gameObject2.name = iChildName;
				gameObject2.transform.localPosition = new Vector3(0.195f, 0.123f, -0.01f);
			}
		}
		if (iNewForTab && !DoesChildExist(weaponsMenuButton.gameObject, iChildName))
		{
			GameObject gameObject3 = UnityEngine.Object.Instantiate(prefabExclamationIcon) as GameObject;
			gameObject3.name = iChildName;
			gameObject3.transform.parent = weaponsMenuButton.transform;
			gameObject3.transform.localPosition = new Vector3(0.45f, 0.068f, -0.01f);
		}
	}

	private void AddNewStoreIcon(StoreItem iStoreItem, bool iIsNewIcon)
	{
		AddNewStoreIcon(iStoreItem, iIsNewIcon, iNewForCategory: true, iNewForTab: true);
	}

	private void AddNewStoreIcon(StoreItem iStoreItem, bool iIsNewIcon, bool iNewForCategory, bool iNewForTab)
	{
		if (prefabNewIcon == null)
		{
			Debug.LogWarning("prefabNewIcon is null. NewIcon not found");
			return;
		}
		float z = -0.009f;
		GameObject original;
		string iChildName;
		if (!iIsNewIcon)
		{
			original = prefabSaleIcon;
			iChildName = "SaleIcon";
		}
		else
		{
			original = prefabNewIcon;
			iChildName = "NewIcon";
			z = -0.01f;
		}
		GameController instance = GameController.instance;
		StoreItemRecord storeItemRecord = instance.StoreItemRecords[iStoreItem.ToString()];
		if (!DoesChildExist(storeItems[(int)iStoreItem], iChildName))
		{
			MonoBehaviour.print("ADDED NEWICON: " + iStoreItem);
			GameObject gameObject = UnityEngine.Object.Instantiate(original) as GameObject;
			gameObject.name = iChildName;
			gameObject.transform.parent = storeItems[(int)iStoreItem].transform;
			gameObject.transform.localPosition = new Vector3(1.28f, -0.16f, z);
		}
		if (iNewForCategory)
		{
			StoreCategory storeCategory = storeItemRecord.storeCategory;
			GameObject gameObject2 = null;
			if (storeCategory == StoreCategory.Coin && !DoesChildExist(categoryStoreCoinButton.gameObject, iChildName))
			{
				gameObject2 = UnityEngine.Object.Instantiate(prefabExclamationIcon) as GameObject;
				gameObject2.transform.parent = categoryStoreCoinButton.transform;
			}
			else if (storeCategory == StoreCategory.Boss && !DoesChildExist(categoryStoreBossButton.gameObject, iChildName))
			{
				gameObject2 = UnityEngine.Object.Instantiate(prefabExclamationIcon) as GameObject;
				gameObject2.transform.parent = categoryStoreBossButton.transform;
			}
			else if (storeCategory == StoreCategory.Office && !DoesChildExist(categoryStoreOfficeButton.gameObject, iChildName))
			{
				gameObject2 = UnityEngine.Object.Instantiate(prefabExclamationIcon) as GameObject;
				gameObject2.transform.parent = categoryStoreOfficeButton.transform;
			}
			if (gameObject2 != null)
			{
				gameObject2.name = iChildName;
				gameObject2.transform.localPosition = new Vector3(0.195f, 0.123f, -0.01f);
			}
		}
		if (iNewForTab && !DoesChildExist(storeMenuButton.gameObject, iChildName))
		{
			GameObject gameObject3 = UnityEngine.Object.Instantiate(prefabExclamationIcon) as GameObject;
			gameObject3.name = iChildName;
			gameObject3.transform.parent = storeMenuButton.transform;
			gameObject3.transform.localPosition = new Vector3(0.45f, 0.068f, -0.01f);
		}
	}

	private void RemoveNewIconForWeapon(WeaponInfo iInfo)
	{
		if (iInfo == null)
		{
			return;
		}
		int weaponType = (int)iInfo.WeaponType;
		bool[] newUnlockedWeapons = GameController.instance.NewUnlockedWeapons;
		if (weaponType >= newUnlockedWeapons.Length)
		{
			Debug.LogWarning("NewUnlockedWeapons: " + newUnlockedWeapons.Length + " is incorrect");
			return;
		}
		if (newUnlockedWeapons[weaponType])
		{
			Transform transform = weapons[weaponType].transform.FindChild("NewIcon");
			if (transform != null)
			{
				UnityEngine.Object.DestroyObject(transform.gameObject);
				GameController.instance.NewUnlockedWeapons[weaponType] = false;
			}
			Transform transform2 = weapons[weaponType].transform.FindChild("SaleIcon");
			if (transform2 != null)
			{
				UnityEngine.Object.DestroyObject(transform2.gameObject);
				newUnlockedWeapons[weaponType] = false;
			}
		}
		WeaponCategory weaponCategory = iInfo.WeaponCategory;
		GameObject iCategoryButtonGO = categoryOfficeButton.gameObject;
		switch (weaponCategory)
		{
		case WeaponCategory.Office:
			iCategoryButtonGO = categoryOfficeButton.gameObject;
			break;
		case WeaponCategory.Knife:
			iCategoryButtonGO = categoryKnifeButton.gameObject;
			break;
		case WeaponCategory.Gun:
			iCategoryButtonGO = categoryGunButton.gameObject;
			break;
		case WeaponCategory.Food:
			iCategoryButtonGO = categoryFoodButton.gameObject;
			break;
		case WeaponCategory.Misc:
			iCategoryButtonGO = categoryMiscButton.gameObject;
			break;
		}
		RemoveCategoryIconForWeapon(newUnlockedWeapons, weaponCategory, iCategoryButtonGO);
		bool flag = true;
		for (int i = 0; i < newUnlockedWeapons.Length; i++)
		{
			if (newUnlockedWeapons[i])
			{
				flag = false;
				break;
			}
		}
		if (flag)
		{
			Transform transform3 = weaponsMenuButton.transform.FindChild("NewIcon");
			if (transform3 != null)
			{
				UnityEngine.Object.DestroyObject(transform3.gameObject);
			}
			Transform transform4 = weaponsMenuButton.transform.FindChild("SaleIcon");
			if (transform4 != null)
			{
				UnityEngine.Object.DestroyObject(transform4.gameObject);
			}
		}
	}

	private bool RemoveCategoryIconForWeapon(bool[] iNewUnlockedWeapons, WeaponCategory iCategory, GameObject iCategoryButtonGO)
	{
		bool flag = true;
		Dictionary<WeaponType, WeaponInfo> weaponInfo = GameController.instance.WeaponInfo;
		for (int i = 0; i < iNewUnlockedWeapons.Length; i++)
		{
			if (weaponInfo.ContainsKey((WeaponType)i))
			{
				WeaponCategory weaponCategory = weaponInfo[(WeaponType)i].WeaponCategory;
				if (iNewUnlockedWeapons[i] && weaponCategory == iCategory)
				{
					flag = false;
					break;
				}
			}
		}
		if (flag)
		{
			Transform transform = iCategoryButtonGO.transform.FindChild("NewIcon");
			if (transform != null)
			{
				UnityEngine.Object.DestroyObject(transform.gameObject);
			}
			Transform transform2 = iCategoryButtonGO.transform.FindChild("SaleIcon");
			if (transform2 != null)
			{
				UnityEngine.Object.DestroyObject(transform2.gameObject);
			}
		}
		return flag;
	}

	private void RemoveNewIconForStoreItem(StoreItemRecord iRecord)
	{
		if (iRecord == null)
		{
			return;
		}
		int storeItem = (int)iRecord.storeItem;
		bool[] newUnlockedStoreItems = GameController.instance.NewUnlockedStoreItems;
		if (storeItem >= newUnlockedStoreItems.Length)
		{
			Debug.LogWarning("NewUnlockedStoreItems: " + newUnlockedStoreItems.Length + " is incorrect");
			return;
		}
		if (newUnlockedStoreItems[storeItem])
		{
			MonoBehaviour.print("REMOVED: " + newUnlockedStoreItems[storeItem]);
			Transform transform = storeItems[storeItem].transform.FindChild("NewIcon");
			if (transform != null)
			{
				UnityEngine.Object.DestroyObject(transform.gameObject);
				newUnlockedStoreItems[storeItem] = false;
			}
			Transform transform2 = storeItems[storeItem].transform.FindChild("SaleIcon");
			if (transform2 != null)
			{
				UnityEngine.Object.DestroyObject(transform2.gameObject);
				newUnlockedStoreItems[storeItem] = false;
			}
		}
		StoreCategory storeCategory = iRecord.storeCategory;
		GameObject iCategoryButtonGO = categoryOfficeButton.gameObject;
		switch (storeCategory)
		{
		case StoreCategory.Coin:
			iCategoryButtonGO = categoryStoreCoinButton.gameObject;
			break;
		case StoreCategory.Boss:
			iCategoryButtonGO = categoryStoreBossButton.gameObject;
			break;
		case StoreCategory.Office:
			iCategoryButtonGO = categoryStoreOfficeButton.gameObject;
			break;
		}
		RemoveCategoryIconForStore(newUnlockedStoreItems, storeCategory, iCategoryButtonGO);
		bool flag = true;
		for (int i = 0; i < newUnlockedStoreItems.Length; i++)
		{
			if (newUnlockedStoreItems[i])
			{
				flag = false;
				break;
			}
		}
		if (flag)
		{
			Transform transform3 = storeMenuButton.transform.FindChild("NewIcon");
			if (transform3 != null)
			{
				UnityEngine.Object.DestroyObject(transform3.gameObject);
			}
			Transform transform4 = storeMenuButton.transform.FindChild("SaleIcon");
			if (transform4 != null)
			{
				UnityEngine.Object.DestroyObject(transform4.gameObject);
			}
		}
	}

	private bool RemoveCategoryIconForStore(bool[] iNewUnlockedStoreItems, StoreCategory iCategory, GameObject iCategoryButtonGO)
	{
		bool flag = true;
		Dictionary<string, StoreItemRecord> storeItemRecords = GameController.instance.StoreItemRecords;
		for (int i = 0; i < iNewUnlockedStoreItems.Length; i++)
		{
			string key = ((StoreItem)i).ToString();
			if (storeItemRecords.ContainsKey(key))
			{
				StoreCategory storeCategory = storeItemRecords[key].storeCategory;
				if (iNewUnlockedStoreItems[i] && storeCategory == iCategory)
				{
					flag = false;
					break;
				}
			}
		}
		if (flag)
		{
			Transform transform = iCategoryButtonGO.transform.FindChild("NewIcon");
			if (transform != null)
			{
				UnityEngine.Object.DestroyObject(transform.gameObject);
			}
			Transform transform2 = iCategoryButtonGO.transform.FindChild("SaleIcon");
			if (transform2 != null)
			{
				UnityEngine.Object.DestroyObject(transform2.gameObject);
			}
		}
		return flag;
	}

	private bool DoesChildExist(GameObject iParent, string iChildName)
	{
		bool result = false;
		if (iParent != null)
		{
			Transform transform = iParent.transform.FindChild(iChildName);
			if (transform != null)
			{
				result = true;
			}
		}
		return result;
	}

	private void CreateObjectivePrefabs()
	{
		objDescriptions = new SpriteText[3];
		objCheckBoxes = new UIStateToggleBtn[3];
		float num = -1.2f;
		float num2 = 0.9f;
		for (int i = 0; i < 3; i++)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(prefabObjDescription) as GameObject;
			SpriteText component = gameObject.GetComponent<SpriteText>();
			component.name = "Obj Text:" + i;
			component.transform.localPosition = new Vector3(0.2f, 0f, 0f);
			UIListItemContainer uIListItemContainer = new GameObject("TextPanel").AddComponent<UIListItemContainer>();
			uIListItemContainer.MakeChild(component.gameObject);
			objDescriptions[i] = component;
			UIStateToggleBtn component2 = (UnityEngine.Object.Instantiate(prefabObjCheckBox) as GameObject).GetComponent<UIStateToggleBtn>();
			component2.name = "Obj CheckBox:" + i;
			component2.controlIsEnabled = false;
			component2.transform.localPosition = new Vector3(0f, -0.05f, 0f);
			uIListItemContainer.MakeChild(component2.gameObject);
			component2.SetToggleState("Blank");
			objCheckBoxes[i] = component2;
			objectiveTextPanelList.AddItem(uIListItemContainer);
		}
	}

	private void LoadObjectiveSet(int ObjSetIndex)
	{
		GameController instance = GameController.instance;
		float num = -1.2f;
		float num2 = 0.9f;
		for (int i = 0; i < 3; i++)
		{
			objDescriptions[i].Text = instance.ObjDescription(ObjSetIndex, i);
			if (instance.isObjCompleted(ObjSetIndex, i))
			{
				objCheckBoxes[i].SetToggleState("Checked");
			}
			else
			{
				objCheckBoxes[i].SetToggleState("Blank");
			}
		}
	}

	private void UnlockObjective(int objSet, int objIndex)
	{
		GameController instance = GameController.instance;
		if (instance.UnlockObjective(objSet, objIndex))
		{
			BringInObjectivePanel();
			WaitAndCheckBoxObj(1f, objIndex);
			float seconds = 1f;
			if (instance.isObjSetCompleted(instance.CurrentObjSet))
			{
				BringInObjectivePanel();
				instance.CurrentObjSet++;
				StartCoroutine(WaitAndLoadNewObjSet(seconds, instance.CurrentObjSet, objIndex));
			}
			else
			{
				BringInObjectivePanel();
				StartCoroutine(WaitAndCheckBoxObj(seconds, objIndex));
			}
		}
	}

	private IEnumerator WaitAndCheckBoxObj(float seconds, int objIndex)
	{
		yield return new WaitForSeconds(seconds);
		objCheckBoxes[objIndex].SetToggleState("Checked");
		yield return new WaitForSeconds(1f);
		DismissObjectivePanel();
	}

	private IEnumerator WaitAndLoadNewObjSet(float seconds, int objSet, int objIndex)
	{
		yield return new WaitForSeconds(seconds);
		objCheckBoxes[objIndex].SetToggleState("Checked");
		yield return new WaitForSeconds(1f);
		LoadObjectiveSet(objSet);
		yield return new WaitForSeconds(1f);
		DismissObjectivePanel();
	}

	private void LoadOptions()
	{
		GameController instance = GameController.instance;
		if (instance.Volume == 1f)
		{
			optionSoundOnOffButton.SetToggleState("ON");
		}
		else
		{
			optionSoundOnOffButton.SetToggleState("OFF");
		}
		if (instance.BossVoice == 1f)
		{
			optionBossVoiceOnOffButton.SetToggleState("ON");
		}
		else
		{
			optionBossVoiceOnOffButton.SetToggleState("OFF");
		}
		if (instance.MessageOn)
		{
			optionMsgOnOffButton.SetToggleState("ON");
		}
		else
		{
			optionMsgOnOffButton.SetToggleState("OFF");
		}
		if (instance.PreviousWeaponButtonOn)
		{
			optionPreviousWeaponOnOffButton.SetToggleState("ON");
		}
		else
		{
			optionPreviousWeaponOnOffButton.SetToggleState("OFF");
		}
	}

	public void TurnSoundOnOff()
	{
		GameController instance = GameController.instance;
		if (instance.Volume == 1f)
		{
			instance.Volume = 0f;
		}
		else
		{
			instance.Volume = 1f;
		}
	}

	public void TurnBossVoiceOnOff()
	{
		GameController instance = GameController.instance;
		if (instance.BossVoice == 1f)
		{
			instance.BossVoice = 0f;
		}
		else
		{
			instance.BossVoice = 1f;
		}
	}

	public void TurnHintOnOff()
	{
		GameController instance = GameController.instance;
		instance.HintOn = !instance.HintOn;
	}

	public void TurnMessageOnOff()
	{
		GameController instance = GameController.instance;
		instance.MessageOn = !instance.MessageOn;
	}

	public void TurnPreviousWeaponOnOff()
	{
		GameController.instance.PreviousWeaponButtonOn = !GameController.instance.PreviousWeaponButtonOn;
		UpdatePreviousWeaponButtonLocation();
	}

	public void UpdatePreviousWeaponButtonLocation()
	{
		GameController instance = GameController.instance;
		bool flag = false;
		if (instance.PreviousWeaponButtonOn && !instance.PreviousWeapon.Equals(WeaponType.None) && !isMenuOpened)
		{
			flag = true;
		}
		if (flag)
		{
			GHUtility.MoveTo(previousWeaponButton.gameObject, PREVIOUS_WEAPON_BUTTON_ON, 0.15f);
		}
		else
		{
			GHUtility.MoveTo(previousWeaponButton.gameObject, OFF_SCREEN_VECTOR, 0.15f);
		}
	}

	private void OpenMenu()
	{
		if (GameController.instance.isTestMode)
		{
		}
		GHUtility.PlaySound(Sound.soundButtonClick1);
		if (!isMenuOpened)
		{
			mainMenuPanel.BringIn();
			closeMenuButton.transform.localPosition = CLOSE_MENU_BUTTON_POSITION;
			mainMenuButton.Hide(tf: true);
			isMenuOpened = true;
			coinIcon.renderer.enabled = true;
			GHUtility.MoveTo(coinText.gameObject, COIN_AMOUNT_MENU_OPENED, 0.15f);
			if (GameController.instance.CanShowDiamonds())
			{
				GHUtility.MoveTo(diamondText.gameObject, DIAMOND_AMOUNT_MENU_OPENED, 0.15f);
			}
			BringInReviveButton(isBringIn: true);
			if (GameController.instance.ShowFavBar)
			{
				GHUtility.MoveTo(favWeaponGroup, FAV_BAR_LEFT, 0.15f);
			}
		}
		UpdateOnSaleGUI();
		if (!isOfficeJerkAdded && GameController.instance.saveFile.isOfficeJerkAvailable)
		{
			isOfficeJerkAdded = true;
			InsertStoreItem(StoreCategory.Boss, StoreItem.BossOfficeJerk, 2);
		}
	}

	private void CloseMenu()
	{
		GHUtility.PlaySound(Sound.soundButtonClick1);
		if (!isMenuOpened)
		{
			return;
		}
		mainMenuPanel.Dismiss();
		mainMenuButton.Hide(tf: false);
		isMenuOpened = false;
		coinIcon.renderer.enabled = false;
		GHUtility.MoveTo(coinText.gameObject, COIN_AMOUNT_MENU_CLOSED, 0.15f);
		GHUtility.MoveTo(diamondText.gameObject, DIAMOND_AMOUNT_MENU_CLOSED, 0.15f);
		BringInReviveButton(isBringIn: false);
		closeMenuButton.transform.localPosition = OFF_SCREEN_VECTOR;
		DismissBubblePanel();
		if (mode == HUDMode.Favourite)
		{
			TurnOnFavMode(turnON: false);
		}
		if (mode == HUDMode.Upgrade)
		{
			TurnOnUpgradeMode(isTurnOn: false);
		}
		if (GameController.instance.ShowFavBar)
		{
			if (isFavOpened)
			{
				GHUtility.MoveTo(favWeaponGroup, FAV_BAR_RIGHT, 0.15f);
			}
			else
			{
				GHUtility.MoveTo(favWeaponGroup, FAV_BAR_OFF_SCREEN, 0.15f);
			}
		}
		if (GameController.instance.PreviousWeaponButtonOn)
		{
			UpdatePreviousWeaponButtonLocation();
		}
	}

	public void UpdateReviveCount()
	{
		reviveAmount.Text = GameController.instance.ReviveCount.ToString();
	}

	private void RateGameDelegate()
	{
		GameController.instance.RateGameWithDiamondReward(iNeedToReward: true);
	}

	private void PreviousWeaponDelegate()
	{
		MonoBehaviour.print("Previous Weapon: " + GameController.instance.PreviousWeapon);
		GameObject weapon = GetWeapon(GameController.instance.PreviousWeapon.ToString());
		if (weapon != null)
		{
			SelectWeapon(weapon);
		}
	}

	private void ReviveDelegate()
	{
		if (GameController.instance.ReviveCount > 0)
		{
			new MessageSelectWeapon(WeaponType.Revive);
			GHUtility.PlaySound(Sound.soundButtonClick1);
			return;
		}
		if (Random.value < 0.3f)
		{
			new MessageMakeBossTalk(BossText.NoMoreRevive, BossSound.None, BossExpression.Sad);
		}
		GHUtility.PlaySound(Sound.soundFail);
	}

	private void SlideInOutFavBar()
	{
	}

	private void SlideInFavBar()
	{
	}

	private void SlideOutFavBar()
	{
	}

	private void GotoFacebook()
	{
		string fACEBOOK_ADDRESS = GHConst.FACEBOOK_ADDRESS;
		Application.OpenURL(fACEBOOK_ADDRESS);
	}

	private void BringInMenuSound()
	{
		GHUtility.PlaySound(Sound.soundButtonClick1);
	}

	private void BringInCategorySound()
	{
		GHUtility.PlaySound(Sound.soundButtonClick1);
	}

	private void BringInWeaponsMenu()
	{
		BringInMenuSound();
		UnselectMenuCategory();
		weaponsMenuButton.SetState(1);
		weaponsMenuPanel.transform.localPosition = ZERO_VECTOR;
		switch (GameController.instance.CurrentWeaponCategory)
		{
		case WeaponCategory.Misc:
			BringInCategoryMisc();
			break;
		case WeaponCategory.Gun:
			BringInCategoryGun();
			break;
		case WeaponCategory.Knife:
			BringInCategoryKnife();
			break;
		case WeaponCategory.Food:
			BringInCategoryFood();
			break;
		default:
			BringInCategoryOffice();
			break;
		}
	}

	private void BringInStoreMenu()
	{
		BringInMenuSound();
		UnselectMenuCategory();
		storeMenuButton.SetState(1);
		storeMenuPanel.transform.localPosition = ZERO_VECTOR;
		switch (GameController.instance.CurrentStoreCategory)
		{
		case StoreCategory.Coin:
			BringInStoreCategoryCoin();
			break;
		case StoreCategory.Office:
			BringInStoreCategoryOffice();
			break;
		default:
			BringInStoreCategoryBoss();
			break;
		}
	}

	private void BringInOptionsMenu()
	{
		BringInMenuSound();
		UnselectMenuCategory();
		optionsMenuButton.SetState(1);
		optionsMenuPanel.transform.localPosition = ZERO_VECTOR;
	}

	private void BringInCategoryOffice()
	{
		BringInCategorySound();
		UnselectWeaponCategory();
		categoryOfficeButton.SetState(1);
		ShowWeaponCategory(WeaponCategory.Office);
	}

	private void BringInCategoryGun()
	{
		BringInCategorySound();
		UnselectWeaponCategory();
		categoryGunButton.SetState(1);
		ShowWeaponCategory(WeaponCategory.Gun);
	}

	private void BringInCategoryKnife()
	{
		BringInCategorySound();
		UnselectWeaponCategory();
		categoryKnifeButton.SetState(1);
		ShowWeaponCategory(WeaponCategory.Knife);
	}

	private void BringInCategoryFood()
	{
		BringInCategorySound();
		UnselectWeaponCategory();
		categoryFoodButton.SetState(1);
		ShowWeaponCategory(WeaponCategory.Food);
	}

	private void BringInCategoryMisc()
	{
		BringInCategorySound();
		UnselectWeaponCategory();
		categoryMiscButton.SetState(1);
		ShowWeaponCategory(WeaponCategory.Misc);
	}

	private void BringInStoreCategoryBoss()
	{
		BringInCategorySound();
		categoryStoreBossButton.SetState(1);
		categoryStoreCoinButton.SetState(0);
		categoryStoreOfficeButton.SetState(0);
		ShowStoreCategory(StoreCategory.Boss);
	}

	private void BringInStoreCategoryOffice()
	{
		BringInCategorySound();
		categoryStoreBossButton.SetState(0);
		categoryStoreOfficeButton.SetState(1);
		categoryStoreCoinButton.SetState(0);
		ShowStoreCategory(StoreCategory.Office);
	}

	private void BringInStoreCategoryCoin()
	{
		BringInCategorySound();
		categoryStoreBossButton.SetState(0);
		categoryStoreOfficeButton.SetState(0);
		categoryStoreCoinButton.SetState(1);
		ShowStoreCategory(StoreCategory.Coin);
	}

	private void BringInReviveButton(bool isBringIn)
	{
		GameController instance = GameController.instance;
		if (isBringIn)
		{
			GHUtility.MoveTo(reviveAmount.gameObject, HEART_AMOUNT_MENU_OPENED, 0.15f);
			GHUtility.MoveTo(previousWeaponButton.gameObject, OFF_SCREEN_VECTOR, 0.15f);
		}
		else
		{
			GHUtility.MoveTo(reviveAmount.gameObject, HEART_AMOUNT_MENU_CLOSED, 0.15f);
			UpdatePreviousWeaponButtonLocation();
		}
		GHUtility.MoveTo(previousWeaponButton.gameObject, OFF_SCREEN_VECTOR, 0.15f);
	}

	private void BringInObjectivePanel()
	{
		objectivePanel.BringIn();
	}

	private void DismissObjectivePanel()
	{
		objectivePanel.Dismiss();
	}

	private void GotoFavMode()
	{
		if (mode == HUDMode.Favourite)
		{
			TurnOnFavMode(turnON: false);
		}
		else
		{
			TurnOnFavMode(turnON: true);
		}
	}

	private void GotoUpgradeMode()
	{
		if (mode == HUDMode.Upgrade)
		{
			TurnOnUpgradeMode(isTurnOn: false);
		}
		else
		{
			TurnOnUpgradeMode(isTurnOn: true);
		}
	}

	private void ResetWeaponsAndBoss()
	{
		GameController.instance.ShowBrightLight(0.9f, 0.01f, 0.01f, 0.5f);
		if (GameController.instance.GetTutorialCount(TutorialType.IntroGarbage) < 1 && GameController.instance.GetTutorialCount(TutorialType.IntroAimWeapon) > 0)
		{
			GameController.instance.IncrementTutorialCount(TutorialType.IntroGarbage);
		}
		WeaponController component = GameObject.Find("PlaySceneController").GetComponent<WeaponController>();
		component.destroyAllWeapons();
		if (GameController.instance.currentBossRef != null)
		{
			new MessageSpawnBoss(GameController.instance.currentBossRef.costumeType, Vector3.zero, _forceSpawn: false, _resetPosition: true);
		}
		CloseMenu();
	}

	private void BringInBubblePanel(string text, float waitSeconds = 3f, bool autoDismiss = true)
	{
		bubbleText.Text = text;
		bubblePanel.BringIn();
	}

	private void BringInBubblePanel2(string text, float waitSeconds = 3f, bool autoDismiss = true)
	{
		StopCoroutine("WaitAndBringInBubblePanel");
		StartCoroutine("WaitAndBringInBubblePanel", text);
	}

	private IEnumerator WaitAndBringInBubblePanel(string text)
	{
		bubbleText.Text = text;
		bubblePanel.BringIn();
		float waitSeconds = 3f;
		yield return new WaitForSeconds(waitSeconds);
		DismissBubblePanel();
	}

	private void DismissBubblePanel()
	{
		bubblePanel.Dismiss();
		bubbleText.Text = string.Empty;
	}

	private void UnselectMenuCategory()
	{
		weaponsMenuButton.SetState(0);
		storeMenuButton.SetState(0);
		optionsMenuButton.SetState(0);
		weaponsMenuPanel.transform.localPosition = OFF_SCREEN_VECTOR;
		storeMenuPanel.transform.localPosition = OFF_SCREEN_VECTOR;
		optionsMenuPanel.transform.localPosition = OFF_SCREEN_VECTOR;
	}

	private void UnselectWeaponCategory()
	{
		categoryOfficeButton.SetState(0);
		categoryGunButton.SetState(0);
		categoryKnifeButton.SetState(0);
		categoryFoodButton.SetState(0);
		categoryMiscButton.SetState(0);
	}

	private void ShowWeaponCategory(WeaponCategory iCategory)
	{
		GameController.instance.CurrentWeaponCategory = iCategory;
		foreach (int value in Enum.GetValues(typeof(WeaponCategory)))
		{
			weaponList[(WeaponCategory)value].transform.localPosition = OFF_SCREEN_VECTOR;
			if (iCategory == (WeaponCategory)value)
			{
				weaponList[(WeaponCategory)value].transform.localPosition = WEAPON_LIST_POSITION;
			}
		}
	}

	private void ShowStoreCategory(StoreCategory iCategory)
	{
		GameController.instance.CurrentStoreCategory = iCategory;
		foreach (int value in Enum.GetValues(typeof(StoreCategory)))
		{
			storeList[(StoreCategory)value].transform.localPosition = OFF_SCREEN_VECTOR;
			if (iCategory == (StoreCategory)value)
			{
				storeList[(StoreCategory)value].transform.localPosition = WEAPON_LIST_POSITION;
			}
		}
	}

	public void AddDimScreen()
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(prefabDimScreen) as GameObject;
	}

	private void ShowLanguagePanel()
	{
		languagePanel = UnityEngine.Object.Instantiate(prefabLanguagePanel) as GameObject;
		if (GameController.instance.deviceType == DeviceType.iPad)
		{
			languagePanel.transform.localPosition += new Vector3(0f, 1f, 0f);
		}
		foreach (int value in Enum.GetValues(typeof(Language)))
		{
			Transform transform = languagePanel.transform.FindChild("lang" + (Language)value);
			if (transform != null)
			{
				UIButton component = transform.gameObject.GetComponent<UIButton>();
				component.Data = (Language)value;
				component.SetValueChangedDelegate(ChangeLanguage);
			}
		}
		UIButton component2 = languagePanel.transform.FindChild("CloseButton").gameObject.GetComponent<UIButton>();
		component2.SetValueChangedDelegate(CloseLanguagePanel);
		CloseMenu();
		languageFakeButton = languagePanel.transform.FindChild("FakeButton").gameObject.GetComponent<tk2dSprite>();
	}

	private void CloseLanguagePanel(IUIObject obj)
	{
		if (languagePanel != null)
		{
			UnityEngine.Object.DestroyObject(languagePanel);
		}
	}

	private void ChangeLanguage(IUIObject obj)
	{
		ChangeLanguage((Language)(int)obj.Data);
	}

	private void ChangeLanguage(Language lang)
	{
		GameController instance = GameController.instance;
		FontController fontController = instance.fontController;
		instance.ChangeLanguage(lang);
		ChangeMenuButtonSprite(weaponsMenuButton, "menuWeaponButton", lang);
		ChangeMenuButtonSprite(storeMenuButton, "menuStoreButton", lang);
		ChangeMenuButtonSprite(optionsMenuButton, "menuOptionButton", lang);
		for (int i = 0; i < weaponNames.Length; i++)
		{
			if (!(weaponNames[i] == null))
			{
				SpriteText spriteText = weaponNames[i];
				spriteText.SetFont(fontController.GetWeaponNameFont(), fontController.GetWeaponNameMaterial());
				WeaponInfo weaponInfo = instance.WeaponInfo[(WeaponType)i];
				spriteText.Text = weaponInfo.WeaponName[(int)lang];
			}
		}
		Dictionary<string, StoreItemRecord> storeItemRecords = GameController.instance.StoreItemRecords;
		foreach (string key in storeItemRecords.Keys)
		{
			StoreItemRecord storeItemRecord = storeItemRecords[key];
			if (storeItemRecord != null)
			{
				int storeItem = (int)storeItemRecord.storeItem;
				storeItemDisplayNames[storeItem].SetFont(fontController.GetStoreItemNameFont(), fontController.GetStoreItemNameMaterial());
				storeItemDescriptions[storeItem].SetFont(fontController.GetStoreItemDescriptionFont(), fontController.GetStoreItemDescriptionMaterial());
				storeItemDisplayNames[storeItem].Text = storeItemRecord.displayName[(int)lang];
				storeItemDescriptions[storeItem].Text = storeItemRecord.description[(int)lang];
				storeItemDisplayNames[storeItem].SetCharacterSize(fontController.GetStoreItemNameFontSize());
				storeItemDescriptions[storeItem].SetCharacterSize(fontController.GetStoreItemDescriptionFontSize());
				storeItemDisplayNames[storeItem].SetCharacterSize(fontController.GetStoreItemNameFontSize());
				storeItemDescriptions[storeItem].SetCharacterSize(fontController.GetStoreItemDescriptionFontSize());
			}
		}
		GHUtility.PlaySound(Sound.soundDrop1);
		CloseLanguagePanel(null);
	}

	private void ChangeMenuButtonSprite(UIStateToggleBtn iButton, string iFilePrefix, Language iLanguage)
	{
		Transform transform = iButton.transform.FindChild("Sprite");
		if (transform == null)
		{
			Debug.LogError("Button doesn't contain Sprite gameobject: HUD.ChangeMenuButtonSprite");
			return;
		}
		tk2dSprite component = transform.GetComponent<tk2dSprite>();
		if (component == null)
		{
			Debug.LogError("Button doesn't contain tk2d sprite! Should have it!");
			return;
		}
		string text = iFilePrefix;
		if (iLanguage != 0)
		{
			string text2 = GameController.instance.ConvertLanguageToShort(iLanguage);
			if (text2 != string.Empty)
			{
				text = iFilePrefix + "_" + text2;
			}
		}
		int spriteIdByName = component.GetSpriteIdByName(text);
		if (spriteIdByName > 0)
		{
			component.spriteId = spriteIdByName;
		}
	}

	private void _AddCash(MessageAddCash msg)
	{
		AddCash(msg.Amount);
	}

	private void _AddDiamond(MessageAddDiamond msg)
	{
		AddDiamond(msg.Amount);
		if (!isMenuOpened)
		{
			BringInDiamondTextForDiamondEarn();
		}
	}

	private void BringInDiamondTextForDiamondEarn()
	{
		float iDuration = 0.3f;
		if (isMenuOpened)
		{
			GHUtility.MoveTo(diamondText.gameObject, DIAMOND_AMOUNT_MENU_OPENED, iDuration);
		}
		else
		{
			GHUtility.MoveTo(diamondText.gameObject, DIAMOND_AMOUNT_MENU_CLOSED_SHOW, iDuration);
		}
	}

	private IEnumerator BringOutDiamondTextForDiamondEarn()
	{
		float animationTime = 0.3f;
		yield return new WaitForSeconds(2f);
		if (!isMenuOpened)
		{
			GHUtility.MoveTo(diamondText.gameObject, DIAMOND_AMOUNT_MENU_CLOSED, animationTime);
		}
	}

	private void _AddHeart(MessageAddHeart msg)
	{
		AddHeart(msg.Amount);
	}

	private void _RefreshStore()
	{
		RefreshStore();
	}

	private void _AddDimScreen()
	{
		AddDimScreen();
	}

	private void _BringInReviveButton(MessageBringInReviveButton msg)
	{
		if (msg.IsBringIn)
		{
			BringInReviveButton(isBringIn: true);
		}
		else if (!isMenuOpened)
		{
			BringInReviveButton(isBringIn: false);
		}
	}

	private void _MakeSound()
	{
		Debug.Log("YOOOHOOOO!!");
	}

	private void _UnlockObj(MessageUnlockObj msg)
	{
		UnlockObjective(msg.objSet, msg.objIndex);
	}

	private void _InsertStoreItem(MessageInsertStoreItem msg)
	{
		InsertStoreItem(msg.storeCategory, msg.storeItem);
	}

	private void _UnlockWeapon(MessageUnlockWeapon msg)
	{
		UnlockWeapon(msg.weaponType);
	}

	private void _ShowWeaponPack(MessageShowWeaponPack msg)
	{
		ShowWeaponPack(msg.storeItem);
	}
}
