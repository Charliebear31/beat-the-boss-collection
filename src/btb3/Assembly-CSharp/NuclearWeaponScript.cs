using System.Collections;
using UnityEngine;

public class NuclearWeaponScript : RPGWeaponScript
{
	public float explodeYPos = -0.75f;

	protected float explodeTime = 6f;

	private float explodeTimer;

	public GameObject explosionInitial;

	protected bool firstEx = true;

	protected int dmgCount;

	protected Vector3 animationPos;

	private bool madeBossBlack;

	private bool detonated;

	private Vector3 impactPOS;

	private float cooldownTimer;

	protected float timeBetweenExplosions = 0.5f;

	private bool flipExplosion;

	private Vector3 randExPos;

	public float zoomOutTime = 30f;

	protected bool zoomingOut;

	public GameObject nukeAnimationPrefab;

	private GameObject nukeLWFAnimation;

	public AudioClip dropSound;

	protected override void Start()
	{
		HUD.instance.CloseMainMenu();
		if (GameModel.IsIPad())
		{
			HUD.instance.openMenuButton.transform.localPosition = new Vector3(3f, HUD.instance.openMenuButton.transform.localPosition.y, HUD.instance.openMenuButton.transform.localPosition.z);
		}
		else
		{
			HUD.instance.HideMainMenuButton();
		}
		nukeLWFAnimation = Object.Instantiate(nukeAnimationPrefab, new Vector3(-1.8f, 4.2f, 0f), Quaternion.identity);
	}

	protected override void Update()
	{
		base.Update();
		if (cooldownTimer > 0f)
		{
			cooldownTimer -= Time.deltaTime;
		}
		if (!detonated && theTransform.position.y < explodeYPos)
		{
			detonated = true;
			impactPOS = theTransform.position;
			theTransform.position = GHConst.POS_OFF_SCREEN;
		}
		if (theTransform.position.y < explodeYPos + 1f && !zoomingOut)
		{
			zoomingOut = true;
			TriggerZoomAndExplode();
		}
		if (explodeTimer >= explodeTime && detonated)
		{
			HUD.instance.ShowMainMenuButton();
			DestroyWeapon();
		}
		else if (detonated)
		{
			explodeTimer += Time.deltaTime;
		}
		if (detonated && cooldownTimer <= 0f)
		{
			cooldownTimer = timeBetweenExplosions;
			if (flipExplosion)
			{
				randExPos = new Vector3(Random.Range(-4f, 0f), Random.Range(impactPOS.y - 1.6f, impactPOS.y + 0.6f), 0f);
				flipExplosion = false;
			}
			else
			{
				randExPos = new Vector3(Random.Range(0f, 4f), Random.Range(impactPOS.y - 1.6f, impactPOS.y + 0.6f), 0f);
				flipExplosion = true;
			}
			if (firstEx)
			{
				DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, impactPOS);
				StartCoroutine(createFlash(0.5f));
				firstEx = false;
			}
			else
			{
				DoDamage(explosionRadius, explosionForce, explosionUpwardMult, randExPos);
			}
		}
		else
		{
			theTransform.position += new Vector3(0f, -0.04f, 0f);
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
	}

	public override void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		animationPos = iPosition;
		if (explosionPSInFrontOfBoss)
		{
			animationPos.z = -0.54f;
		}
		cooldownTimer = 2.3f;
		StartCoroutine(ExplodeSoon(iRadius, iPower, iUpwardMult, iPosition));
	}

	public IEnumerator ExplodeSoon(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		SoundManager.instance.PlaySound(dropSound, new Vector3(0f, 0f, 0f));
		yield return new WaitForSeconds(2.3f);
		DoExplosion(explosionPrefab[base.weaponLevelInInt], iPower, 0f, iRadius, iUpwardMult, new Vector3(0f, 0f, 0f));
		DoDamage(iRadius, iPower, iUpwardMult, iPosition);
	}

	public void DoDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		if (iPower > 0f)
		{
			BodyPart body = PlayScene.instance.GetBoss().body;
			SendBossDamage(body);
			AddForceAndTorque(iPower, 0f, iRadius, iUpwardMult, iPosition);
			PlayScene.instance.GetBoss().SeverBossLimb(BodyPartType.Head, Vector3.zero, isRelativeForce: false, doEvenIfDead: true, 10f + Random.Range(-2f, 2f));
			PlayScene.instance.GetBoss().SeverBossLimb(BodyPartType.RightHand, Vector3.zero, isRelativeForce: false, doEvenIfDead: true, 10f + Random.Range(-2f, 2f));
			PlayScene.instance.GetBoss().SeverBossLimb(BodyPartType.LeftHand, Vector3.zero, isRelativeForce: false, doEvenIfDead: true, 10f + Random.Range(-2f, 2f));
			PlayScene.instance.GetBoss().SeverBossLimb(BodyPartType.RightFoot, Vector3.zero, isRelativeForce: false, doEvenIfDead: true, 10f + Random.Range(-2f, 2f));
			PlayScene.instance.GetBoss().SeverBossLimb(BodyPartType.LeftFoot, Vector3.zero, isRelativeForce: false, doEvenIfDead: true, 10f + Random.Range(-2f, 2f));
		}
	}

	protected IEnumerator createFlash(float waitTime)
	{
		PlayScene.instance.whiteLightController.SetPositionFront();
		PlayScene.instance.whiteLightController.SetAlpha(1f, 0.3f);
		yield return new WaitForSeconds(waitTime * 0.8f);
		if (base.weaponLevelInInt == 1 && !madeBossBlack)
		{
			madeBossBlack = true;
			float num = 0.2f;
			PlayScene.instance.GetBoss().changeEntireBossColour(new Color(num, num, num, 1f), 0.2f, dontHealColourUntilNextDeath: true, autoHealColor: true, 20f);
		}
		yield return new WaitForSeconds(waitTime * 0.2f);
		PlayScene.instance.mainCamera.GetComponent<CameraScript>().shakeCamera(0.15f, 0.00029f);
		PlayScene.instance.whiteLightController.SetAlpha(0f, 1f);
	}

	private void TriggerZoomAndExplode()
	{
		PlayScene.instance.mainCameraScript.ZoomToSize(3.5f, 2f, 2f, 0.5f);
		if (nukeLWFAnimation != null)
		{
			nukeLWFAnimation.GetComponent<LWFSprite>().PlayClipOnce(1, 115);
		}
	}
}
