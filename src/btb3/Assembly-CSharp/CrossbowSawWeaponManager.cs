using UnityEngine;

public class CrossbowSawWeaponManager : WeaponManager
{
	public bool bowInFrontOfBoss = true;

	public GameObject Buzzsaw;

	public float[] accuracyAngle = new float[2];

	public AudioClip loadingSound;

	public GameObject RopeUnloaded;

	public GameObject RopeLoaded;

	public float loadingTime = 0.375f;

	protected AudioSource sawSound;

	protected BossScript boss;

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
			sawSound = SoundManager.instance.PlaySound(loadingSound, theTransform.position);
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
			if (sawSound != null)
			{
				sawSound.Stop();
			}
			break;
		}
		if (!flag)
		{
			return;
		}
		WeaponScript weaponScript = CreateWeapon(iTouchedGO, Buzzsaw.transform.position, iEndedPos, launchForce, iTouchType);
		if (!(weaponScript == null))
		{
			Vector3 iLaunchVector = theTransform.position - iEndedPos;
			iLaunchVector.z = 0f;
			iLaunchVector.Normalize();
			LaunchWeapon(weaponScript, iLaunchVector, launchForce, tapToAutoAim);
			if (RopeLoaded != null && RopeUnloaded != null)
			{
				RopeUnloaded.SetActive(value: true);
				RopeLoaded.SetActive(value: false);
				Buzzsaw.SetActive(value: false);
			}
			Invoke("LoadBow", coolDownTimer - loadingTime);
		}
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
		if (gameObject != null)
		{
			weaponScript = gameObject.GetComponent<WeaponScript>();
			weaponScript.InitWeaponScript(iBeganPos, GetWeaponLevel());
		}
		if (isCustomizable && weaponScript != null)
		{
			weaponScript.InitializeCustomization(currentSkin);
		}
		return weaponScript;
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		Vector3 zero = Vector3.zero;
		zero = iLaunchVector;
		int num = GetWeaponLevel();
		if (accuracyAngle[num] != 0f)
		{
			float z = Random.Range((0f - accuracyAngle[num]) * 0.5f, accuracyAngle[num] * 0.5f);
			zero = Quaternion.Euler(0f, 0f, z) * zero;
		}
		iWeaponScript.GetComponent<Rigidbody>().AddForce(zero.normalized * iLaunchForce, ForceMode.Acceleration);
		Quaternion rotation = Quaternion.LookRotation(zero, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		iWeaponScript.transform.rotation = rotation;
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
		if (RopeLoaded != null && RopeUnloaded != null)
		{
			RopeUnloaded.SetActive(value: false);
			RopeLoaded.SetActive(value: true);
			Buzzsaw.SetActive(value: true);
			sawSound = SoundManager.instance.PlaySound(loadingSound, theTransform.position);
		}
	}
}
