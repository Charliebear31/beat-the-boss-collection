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
		if (explodeTimer >= explodeTime && detonated)
		{
			DestroyWeapon();
		}
		else
		{
			explodeTimer += Time.deltaTime;
		}
		if (detonated && cooldownTimer <= 0f)
		{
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
			cooldownTimer = timeBetweenExplosions;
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
		DoExplosion(explosionPrefab[base.weaponLevelInInt], iPower, 0f, iRadius, iUpwardMult, animationPos);
		DoDamage(iRadius, iPower, iUpwardMult, iPosition);
	}

	public void DoDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		if (iPower > 0f)
		{
			BodyPart body = PlayScene.instance.GetBoss().body;
			SendBossDamage(body);
			AddForceAndTorque(iPower, 0f, iRadius, iUpwardMult, iPosition);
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
			float darkness = 0.2f;
			PlayScene.instance.GetBoss().changeEntireBossColour(new Color(darkness, darkness, darkness, 1f), 0.2f, dontHealColourUntilNextDeath: true, autoHealColor: true, 20f);
		}
		yield return new WaitForSeconds(waitTime * 0.2f);
		PlayScene.instance.mainCameraScript.shakeCamera(0.1f, 0.00029f);
		PlayScene.instance.whiteLightController.SetAlpha(0f, 1f);
	}
}
