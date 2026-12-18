using System;
using UnityEngine;

public class BowAndArrowWeaponManager : WeaponManager
{
	[Serializable]
	public class arrowInfo
	{
		public GameObject arrowPrefab;

		public string arrowImageName;

		public float[] arrowChance;

		public arrowInfo(string imageName, float lv1chance, float lv2chance)
		{
			arrowPrefab = null;
			arrowImageName = imageName;
			arrowChance = new float[2] { lv1chance, lv2chance };
		}
	}

	public bool bowInFrontOfBoss = true;

	public GameObject Arrow;

	public float[] accuracyAngle = new float[2];

	public GameObject BowImage;

	public string LoadedBowImage = "BowPulled";

	public string UnloadedBowImage = "Bow";

	public arrowInfo[] Arrows = new arrowInfo[3]
	{
		new arrowInfo("Arrow", 0.8f, 0.4f),
		new arrowInfo("ArrowFire", 0.2f, 0.3f),
		new arrowInfo("ArrowIce", 0f, 0.3f)
	};

	protected bool slowNextArrow;

	protected BossScript boss;

	private int HitChain;

	private const int OBJ_HIT_CHAIN_REQ = 20;

	private bool fiveArrowNext;

	protected override void Start()
	{
		base.Start();
		boss = PlayScene.instance.GetBoss();
		LoadBow();
	}

	protected override void Update()
	{
		base.Update();
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		bool flag = false;
		if (!boss)
		{
			boss = PlayScene.instance.GetBoss();
		}
		switch (iTouchType)
		{
		case TouchType.OnBegan:
		{
			Vector3 vector = Vector3.zero;
			if (boss != null)
			{
				vector = (iBeganPos - boss.head.transform.position).normalized;
			}
			RotateBow(vector);
			Vector3 position = iBeganPos - vector * 0.15f;
			if (bowInFrontOfBoss)
			{
				position.z = -0.54f;
			}
			else
			{
				position.z = -0.48f;
			}
			theTransform.position = position;
			initialAutoFireTimer = coolDownInitialAutoFire;
			break;
		}
		case TouchType.OnMoved:
		{
			Vector3 aimVector = iEndedPos - theTransform.position;
			RotateBow(aimVector);
			if (initialAutoFireTimer <= 0f && coolDownTimer <= 0f)
			{
				flag = true;
				coolDownTimer = coolDownAutoFire[GetWeaponLevel()];
			}
			break;
		}
		case TouchType.OnEnded:
			theTransform.position = GHConst.POS_OFF_SCREEN;
			break;
		}
		if (!flag)
		{
			return;
		}
		WeaponScript weaponScript = CreateWeapon(iTouchedGO, Arrow.transform.position, iEndedPos, launchForce, iTouchType);
		if (weaponScript == null)
		{
			return;
		}
		Vector3 iLaunchVector = theTransform.position - iEndedPos;
		iLaunchVector.z = 0f;
		iLaunchVector.Normalize();
		LaunchWeapon(weaponScript, iLaunchVector, launchForce, tapToAutoAim);
		if (fiveArrowNext)
		{
			Vector3 zero = Vector3.zero;
			zero.x = iLaunchVector.y * -1f;
			zero.y = iLaunchVector.x;
			for (int i = -2; i <= 2; i++)
			{
				WeaponScript weaponScript2 = CreateWeapon(iTouchedGO, Arrow.transform.position + zero * 0.1f * i, iEndedPos, launchForce, iTouchType);
				if (i == 0)
				{
					BowAndArrowWeaponScript obj = (BowAndArrowWeaponScript)weaponScript2;
					obj.arrowHitDelegate = (BowAndArrowWeaponScript.ArrowHitDelegate)Delegate.Combine(obj.arrowHitDelegate, new BowAndArrowWeaponScript.ArrowHitDelegate(ArrowHitHandler));
				}
				LaunchWeapon(weaponScript2, iLaunchVector, launchForce, tapToAutoAim);
			}
			fiveArrowNext = false;
		}
		tk2dSprite component = BowImage.GetComponent<tk2dSprite>();
		component.SetSprite(UnloadedBowImage);
		Arrow.GetComponent<Renderer>().enabled = false;
		Invoke("LoadBow", coolDownTimer / 2f);
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
		if (gameObject != null)
		{
			weaponScript = gameObject.GetComponent<WeaponScript>();
			weaponScript.InitWeaponScript(iBeganPos, GetWeaponLevel());
			if (weaponID == WeaponID.BowAndArrow && !fiveArrowNext)
			{
				BowAndArrowWeaponScript obj = (BowAndArrowWeaponScript)weaponScript;
				obj.arrowHitDelegate = (BowAndArrowWeaponScript.ArrowHitDelegate)Delegate.Combine(obj.arrowHitDelegate, new BowAndArrowWeaponScript.ArrowHitDelegate(ArrowHitHandler));
			}
		}
		return weaponScript;
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		Vector3 zero = Vector3.zero;
		zero = iLaunchVector;
		int num = GetWeaponLevel();
		if (accuracyAngle[num] != 0f && !fiveArrowNext)
		{
			float z = UnityEngine.Random.Range((0f - accuracyAngle[num]) * 0.5f, accuracyAngle[num] * 0.5f);
			zero = Quaternion.Euler(0f, 0f, z) * zero;
		}
		if (slowNextArrow)
		{
			iLaunchForce *= 0.75f;
		}
		iWeaponScript.GetComponent<Rigidbody>().AddForce(zero.normalized * iLaunchForce, ForceMode.Acceleration);
		Quaternion rotation = Quaternion.LookRotation(zero, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		iWeaponScript.transform.rotation = rotation;
	}

	protected Vector3 ShakeBow(Vector3 aimVector)
	{
		return aimVector;
	}

	protected virtual void RotateBow(Vector3 aimVector)
	{
		if (aimVector != Vector3.zero)
		{
			Quaternion rotation = Quaternion.LookRotation(aimVector, new Vector3(0f, 0f, 1f));
			rotation.x = 0f;
			rotation.y = 0f;
			base.gameObject.transform.rotation = rotation;
		}
	}

	protected virtual void LoadBow()
	{
		BowImage.GetComponent<tk2dSprite>().SetSprite(LoadedBowImage);
		tk2dSprite component = Arrow.GetComponent<tk2dSprite>();
		float num = UnityEngine.Random.value;
		int num2 = GetWeaponLevel();
		arrowInfo[] arrows = Arrows;
		foreach (arrowInfo arrowInfo in arrows)
		{
			if ((num -= arrowInfo.arrowChance[num2]) < 0f)
			{
				component.SetSprite(arrowInfo.arrowImageName);
				weaponPrefab = arrowInfo.arrowPrefab;
				break;
			}
		}
		if (fiveArrowNext)
		{
			weaponPrefab = Arrows[1].arrowPrefab;
		}
		slowNextArrow = weaponPrefab != Arrows[0].arrowPrefab;
		Arrow.GetComponent<Renderer>().enabled = true;
	}

	protected void ArrowHitHandler(bool HitBoss)
	{
		if (HitBoss)
		{
			HitChain++;
			if (HitChain == 19)
			{
				fiveArrowNext = true;
			}
			else if (HitChain == 20)
			{
				ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia8, 1);
				HitChain = 0;
			}
		}
		else
		{
			HitChain = 0;
		}
	}
}
