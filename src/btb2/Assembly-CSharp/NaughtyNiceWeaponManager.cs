using System.Collections;
using UnityEngine;

public class NaughtyNiceWeaponManager : WeaponManager
{
	private GameObject touchedGO;

	private Vector3 touchedPosition;

	private TouchType touchtype;

	private int numOfArrows = 1;

	private bool canFire;

	private bool setIsNaughty;

	private bool naughtyButtonSwitchOn;

	private bool niceButtonSwitchOn;

	public Vector3 initialPosition = new Vector3(1f, -0.869f, -5f);

	public Vector3 initialPositionIpad = new Vector3(1f, -1.1f, -5f);

	public NaughtyNiceButton TriggerNice;

	public NaughtyNiceButton TriggerNaughty;

	protected bool isDropping;

	public Collider nice;

	public Collider naughty;

	public GameObject bossName;

	private BossID tmpBossID;

	protected override void Start()
	{
		tmpBossID = PlayScene.instance.GetBoss().bossID;
		base.Start();
		base.transform.position = GetInitialPosition();
		Debug.Log("initial" + base.transform.position);
		coolDownTimer = 0f;
		initialAutoFireTimer = coolDownInitialAutoFire;
		bossName.GetComponent<SpriteText>().Text = GameModel.instance.GetBossInfo(PlayScene.instance.GetBoss().bossID).GetBossName();
	}

	protected override void Update()
	{
		if (tmpBossID != PlayScene.instance.GetBoss().bossID && bossName != null)
		{
			tmpBossID = PlayScene.instance.GetBoss().bossID;
			bossName.GetComponent<SpriteText>().Text = GameModel.instance.GetBossInfo(PlayScene.instance.GetBoss().bossID).GetBossName();
		}
		base.Update();
	}

	protected override void Awake()
	{
		base.Awake();
		TriggerNice.ButtonPressedEvent += TriggerPressedNice;
		TriggerNaughty.ButtonPressedEvent += TriggerPressedNaughty;
		TriggerNice.viewCamera = PlayScene.instance.mainCamera;
		TriggerNaughty.viewCamera = PlayScene.instance.mainCamera;
	}

	private void TriggerPressedNice(NaughtyNiceButton iButton)
	{
		setIsNaughty = false;
	}

	private void TriggerPressedNaughty(NaughtyNiceButton iButton)
	{
		setIsNaughty = true;
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		naughtyButtonSwitchOn = false;
		niceButtonSwitchOn = false;
		if (nice.bounds.Contains(iEndedPos))
		{
			niceButtonSwitchOn = true;
		}
		if (naughty.bounds.Contains(iEndedPos))
		{
			naughtyButtonSwitchOn = true;
		}
		if (naughtyButtonSwitchOn || niceButtonSwitchOn)
		{
			touchedGO = iTouchedGO;
			touchedPosition = iEndedPos;
			touchtype = iTouchType;
			canFire = false;
			if (iTouchType == TouchType.OnBegan && coolDownTimer <= 0f)
			{
				canFire = true;
				initialAutoFireTimer = coolDownInitialAutoFire;
				coolDownTimer = coolDownClick[GetWeaponLevel()];
			}
			else if (iTouchType == TouchType.OnMoved && (double)initialAutoFireTimer <= 0.0 && coolDownTimer <= 0f)
			{
				canFire = true;
				coolDownTimer = coolDownAutoFire[GetWeaponLevel()];
			}
			if (canFire)
			{
				if (PlayScene.instance.GetCurrentBoss().currentHP < 30f)
				{
					_ = PlayScene.instance.GetCurrentBoss().currentHP > 0f;
				}
				else
					_ = 0;
				numOfArrows = maximumCount[GetWeaponLevel()] / 10;
				StartCoroutine(ShootArrows(center: false));
			}
		}
	}

	public override void InitWeaponManager(WeaponID iWeaponID)
	{
		base.InitWeaponManager(iWeaponID);
	}

	public override void DeselectWeaponManager()
	{
		if (this != null && base.gameObject != null)
		{
			Object.Destroy(base.gameObject);
		}
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		if (naughtyButtonSwitchOn && !niceButtonSwitchOn)
		{
			isDropping = true;
			WeaponScript weaponScript = null;
			weaponScript = base.CreateWeapon(iTouchedGO, iEndedPos, iEndedPos, iLaunchForce, iTouchType);
			weaponScript.GetComponent<NaughtyNiceWeaponScript>().isNaughty = true;
			return weaponScript;
		}
		if (!naughtyButtonSwitchOn && niceButtonSwitchOn)
		{
			WeaponScript weaponScript2 = null;
			weaponScript2 = base.CreateWeapon(iTouchedGO, iEndedPos, iEndedPos, iLaunchForce, iTouchType);
			weaponScript2.GetComponent<NaughtyNiceWeaponScript>().isNaughty = false;
			return weaponScript2;
		}
		return null;
	}

	protected IEnumerator ShootArrows(bool center)
	{
		float step2 = 0.05f;
		if (numOfArrows > 20)
		{
			step2 = 1.5f / (float)numOfArrows;
		}
		for (int i = 0; i <= numOfArrows; i++)
		{
			if (!PlayScene.instance.GetCurrentBoss().IsBossDead() && (niceButtonSwitchOn || naughtyButtonSwitchOn))
			{
				Vector3 centerPosition = PlayScene.instance.GetBoss().head.transform.position;
				CreateWeapon(touchedGO, centerPosition, centerPosition, 0f, touchtype);
				yield return new WaitForSeconds(Random.Range(0.05f, 0.1f));
			}
		}
		naughtyButtonSwitchOn = false;
		niceButtonSwitchOn = false;
	}

	protected Vector3 GetInitialPosition()
	{
		if (GameModel.IsHudIPad())
		{
			Debug.Log("Ipad");
			return initialPositionIpad;
		}
		float aspect = Camera.main.aspect;
		float num = 0.985f;
		float num2 = 0.675f;
		float x = (aspect - num2) / num;
		return new Vector3(x, -0.869f, -5f);
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
	}
}
