using System.Collections;
using UnityEngine;

public class NuclearWeaponManagerScript : FPSWeaponManager
{
	public NukeAimScript nukeAimScript;

	public float launchVolume = 0.8f;

	public AudioClip launchDetectedSound;

	public AudioClip launchSound;

	public AudioClip laserSound;

	public AudioClip aimingSound;

	public float nukeStartY = 2.5f;

	private float launchTime = 2.5f;

	private float flyTime = 2f;

	private float mushroomTime = 10f;

	protected bool launched;

	protected bool canLaunchAgain = true;

	protected float startLaunchTime = -1f;

	private bool touchBeginInCoolDown;

	private float touchCoolDownTime = 1.5f;

	protected float launchedTime = -100f;

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
	}

	private IEnumerator PlayAimingSoundSoon(Vector3 iPos)
	{
		float aimVolume = 0.4f;
		yield return new WaitForSeconds(0.5f);
		if (canLaunchAgain && nukeAimScript.isAiming)
		{
			SoundManager.instance.PlaySound(aimingSound, iPos, aimVolume);
		}
		yield return new WaitForSeconds(0.8f);
		if (canLaunchAgain && nukeAimScript.isAiming)
		{
			SoundManager.instance.PlaySound(aimingSound, iPos, aimVolume);
		}
	}

	private IEnumerator StartTouchBeginCoolDown()
	{
		touchBeginInCoolDown = true;
		yield return new WaitForSeconds(touchCoolDownTime);
		touchBeginInCoolDown = false;
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		theTransform.position = new Vector3(maincamera.transform.position.x, theTransform.position.y, theTransform.position.z);
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			if (!touchBeginInCoolDown && canLaunchAgain)
			{
				StartCoroutine(StartTouchBeginCoolDown());
				Transform headTransform = PlayScene.instance.GetCurrentBoss().headTransform;
				if (headTransform == null)
				{
					MonoBehaviour.print("NULL HEAD");
					break;
				}
				SoundManager.instance.PlaySound(laserSound, headTransform.position);
				StartCoroutine(PlayAimingSoundSoon(headTransform.position));
				nukeAimScript.StartAiming(headTransform);
			}
			break;
		case TouchType.OnMoved:
			if (canLaunchAgain && nukeAimScript.timer > launchTime)
			{
				startLaunchTime = -1f;
				Transform headTransform2 = PlayScene.instance.GetCurrentBoss().headTransform;
				Vector3 iPosition = iEndedPos;
				if (headTransform2 != null)
				{
					iPosition = headTransform2.position;
				}
				if (launchSound != null)
				{
					SoundManager.instance.PlaySound(launchSound, iPosition, launchVolume);
				}
				if (launchDetectedSound != null)
				{
					SoundManager.instance.PlaySound(launchDetectedSound, iPosition);
				}
				launchedTime = Time.time;
				LaunchNuke();
			}
			break;
		case TouchType.OnEnded:
			if (!launched)
			{
				nukeAimScript.StopAiming();
			}
			break;
		}
	}

	protected void LaunchNuke()
	{
		StartCoroutine(ExecuteLaunch());
	}

	protected IEnumerator ExecuteLaunch()
	{
		launched = true;
		canLaunchAgain = false;
		yield return new WaitForSeconds(flyTime);
		CreateNuke();
		launched = false;
		StartCoroutine(nukeAimScript.StopAimingSoon(0.5f));
		yield return new WaitForSeconds(mushroomTime);
		MonoBehaviour.print("CAN LAUNCH AGAIN");
		canLaunchAgain = true;
	}

	protected WeaponScript CreateNuke()
	{
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		Transform bossHeadTransform = PlayScene.instance.GetBossHeadTransform();
		float x = 0f;
		if (bossHeadTransform != null)
		{
			x = bossHeadTransform.position.x;
		}
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(weaponPrefab, new Vector3(x, nukeStartY, 0f));
		if (gameObject != null)
		{
			weaponScript = gameObject.GetComponent<WeaponScript>();
			weaponScript.InitWeaponScript(new Vector3(x, nukeStartY, 0f), GetWeaponLevel());
			Vector3 forward = new Vector3(0f, -1f, 0f);
			Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			weaponScript.transform.rotation = rotation;
			if (isCustomizable && weaponScript != null)
			{
				weaponScript.InitializeCustomization(currentSkin);
			}
		}
		return weaponScript;
	}
}
