using System.Collections;
using UnityEngine;

public class GrappleChainsawWeaponScript : PointTowardsBossActionMeleeWeapon
{
	private bool isRevvedUp;

	public float timeToRevUp = 0.5f;

	public float[] timeToRevDownByLevel = new float[2] { 2f, 4.5f };

	private bool firstGrab = true;

	public AudioClip onSound;

	public AudioClip offSound;

	public int hitCount;

	public GameObject secondaryExplosion;

	public GameObject firePoint;

	public GameObject barrelPoint;

	public GameObject grappleHook;

	public GameObject sawPiece;

	public GameObject grappleRope;

	public float grapplRevTime = 1f;

	private bool canGrapple;

	public bool isGrappleLaunched;

	public float grappleIdleTime = 1f;

	public float minGrappleDistance;

	public float maxGrappleDistance;

	public AudioClip launchSound;

	public double fireRate = 0.2;

	private double timestamp;

	public GameObject bloodPrefab;

	public string bloodStringName;

	private int bloodLevel;

	private int bloodTimer;

	protected override void Start()
	{
		base.Start();
		stopBlades();
		GrappleChainsawSawScript component = sawPiece.GetComponent<GrappleChainsawSawScript>();
		component.SetSawLevel(base.weaponLevelInInt);
	}

	protected override void Update()
	{
		base.Update();
		if (canGrapple && !isGrappleLaunched && (double)Time.fixedTime - timestamp > fireRate)
		{
			timestamp = Time.time;
			BossScript boss = PlayScene.instance.GetBoss();
			double num = base.gameObject.transform.position.x - boss.head.gameObject.transform.position.x;
			double num2 = base.gameObject.transform.position.y - boss.head.gameObject.transform.position.y;
			if (num * num + num2 * num2 > (double)(minGrappleDistance * minGrappleDistance) && num * num + num2 * num2 < (double)(maxGrappleDistance * maxGrappleDistance))
			{
				MonoBehaviour.print("dist: " + (num * num + num2 * num2) + " / " + minGrappleDistance * minGrappleDistance);
				isGrappleLaunched = true;
				StartCoroutine(grappleLaunch(boss.head.gameObject.transform.position));
			}
			GetComponent<AutoDestroyObject>().ResetDestroyTimer();
		}
	}

	protected override void OnDragBegin()
	{
		base.OnDragBegin();
		StartCoroutine(revUpGrappleEnum());
		if (firstGrab)
		{
			firstGrab = false;
			if (onSound != null)
			{
				GHTool.PlaySound(onSound);
			}
			startBlades();
			StartCoroutine(revUpEnum(timeToRevUp));
		}
		else
		{
			StopAllCoroutines();
			StartCoroutine(revUpGrappleEnum());
		}
	}

	protected override void OnDragEnd()
	{
		canGrapple = false;
		base.OnDragEnd();
		grappleHook.GetComponent<GrappleChainsawHookScript>().EndGrapple();
		StopAllCoroutines();
		StartCoroutine(revDownEnum(timeToRevDownByLevel[base.weaponLevelInInt]));
	}

	public virtual void publicRunHitCoolDownTimer()
	{
		StartCoroutine(RunHitCoolDownTimer());
	}

	public virtual void AddBlood()
	{
		bloodLevel++;
		tk2dSprite component = bloodPrefab.GetComponent<tk2dSprite>();
		int num = 0;
		if (bloodLevel >= 3)
		{
			num = component.GetSpriteIdByName(bloodStringName + "2");
		}
		else if (bloodLevel == 2)
		{
			num = component.GetSpriteIdByName(bloodStringName + "1");
		}
		else if (bloodLevel <= 1)
		{
			num = component.GetSpriteIdByName("GrappleChainsaw");
		}
		if (num != 0)
		{
			component.spriteId = num;
		}
		component.spriteId = num;
		StartCoroutine(undoBlood(component, component.GetSpriteIdByName("GrappleChainsaw")));
		bloodTimer += 15;
	}

	private void stopBlades()
	{
		GetComponentInChildren<AutoRotateScript>().RotateFlag = false;
		AutoShakeScript[] componentsInChildren = GetComponentsInChildren<AutoShakeScript>();
		AutoShakeScript[] array = componentsInChildren;
		foreach (AutoShakeScript autoShakeScript in array)
		{
			autoShakeScript.shakeFlag = false;
		}
		GetComponent<AudioRepeatScript>().StopLoop();
		if (offSound != null && !firstGrab)
		{
			GHTool.PlaySound(offSound, base.transform.position);
		}
		sawPiece.GetComponent<GrappleChainsawSawScript>().isSawOn = false;
	}

	private void startBlades()
	{
		GetComponentInChildren<AutoRotateScript>().RotateFlag = true;
		AutoShakeScript[] componentsInChildren = GetComponentsInChildren<AutoShakeScript>();
		AutoShakeScript[] array = componentsInChildren;
		foreach (AutoShakeScript autoShakeScript in array)
		{
			autoShakeScript.shakeFlag = true;
		}
		GetComponent<AudioRepeatScript>().StartLoop();
		sawPiece.GetComponent<GrappleChainsawSawScript>().isSawOn = true;
	}

	private IEnumerator undoBlood(tk2dSprite iSprite, int iSpriteID)
	{
		yield return new WaitForSeconds(15f);
		bloodTimer -= 15;
		if (bloodTimer <= 0)
		{
			iSprite.spriteId = iSpriteID;
			bloodLevel = 0;
		}
	}

	private IEnumerator revUpEnum(float revTime)
	{
		yield return new WaitForSeconds(revTime);
		isRevvedUp = true;
	}

	private IEnumerator revUpGrappleEnum()
	{
		yield return new WaitForSeconds(grapplRevTime);
		canGrapple = true;
	}

	private IEnumerator revDownEnum(float revTime)
	{
		yield return new WaitForSeconds(revTime);
		isRevvedUp = false;
		firstGrab = true;
		if (offSound != null)
		{
			GHTool.PlaySound(offSound);
		}
		stopBlades();
		GHScaledRopeScript rope = grappleRope.GetComponent<GHScaledRopeScript>();
		GrappleChainsawHookScript hook = grappleHook.GetComponent<GrappleChainsawHookScript>();
		hook.isActive = false;
		grappleHook.transform.position = barrelPoint.transform.position;
		rope.RetractRope();
		tk2dSprite grappleImage = grappleHook.GetComponent<tk2dSprite>();
		int iSpriteID = grappleImage.GetSpriteIdByName("GrappleHead");
		grappleImage.spriteId = iSpriteID;
		isGrappleLaunched = false;
	}

	private IEnumerator grappleLaunch(Vector3 ipos)
	{
		ipos.z = grappleHook.transform.position.z;
		GHScaledRopeScript rope = grappleRope.GetComponent<GHScaledRopeScript>();
		GrappleChainsawHookScript hook = grappleHook.GetComponent<GrappleChainsawHookScript>();
		hook.isActive = true;
		GHTool.PlaySound(launchSound);
		grappleHook.transform.position = ipos;
		rope.RescaleRope();
		tk2dSprite grappleImage = grappleHook.GetComponent<tk2dSprite>();
		int iSpriteID2 = grappleImage.GetSpriteIdByName("GrappleHead");
		grappleImage.spriteId = iSpriteID2;
		yield return new WaitForSeconds(grappleIdleTime);
		hook.isActive = false;
		grappleHook.transform.position = barrelPoint.transform.position;
		rope.RetractRope();
		iSpriteID2 = grappleImage.GetSpriteIdByName("GrappleHead");
		grappleImage.spriteId = iSpriteID2;
		isGrappleLaunched = false;
	}
}
