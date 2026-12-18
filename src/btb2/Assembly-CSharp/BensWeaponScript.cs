using System.Collections;
using UnityEngine;

public class BensWeaponScript : MeleeWeaponScript
{
	public PhysicMaterial heavyFrictionMat;

	public PhysicMaterial noneMat;

	public AudioClip soundMeow;

	public AudioClip soundGrowl;

	public AudioClip soundSpinning;

	public AudioClip soundEating;

	public AudioClip[] soundHit;

	public float pickupSpeed = 3f;

	public float getUpBufferZone = 5f;

	public float fullyChargedLvl = 180f;

	public float hitGroundMultiplier = 1f;

	public float baseForceRange = 10f;

	public float bossUpwardMulti = 1f;

	public float bossTorqueMulti = 1f;

	public string spinningImage = string.Empty;

	public string nonSpinningImage1 = string.Empty;

	public string nonSpinningImage2 = string.Empty;

	public GameObject spinningEffect;

	protected GameObject spinningEffectGO;

	protected ParticleSystem spinningPS;

	protected float spikyAngVelZ;

	protected float greatestAV;

	protected Vector3 updateAngVel;

	public float moveDelay = 1f;

	public float standingForceAway = 500f;

	protected bool toClose;

	public float toCloseDis;

	protected bool isSpinning;

	protected bool held;

	protected bool rightOfBoss;

	protected bool canCallSpinSound;

	protected override void Awake()
	{
		base.Awake();
		isSpinning = false;
		rightOfBoss = false;
		toClose = false;
		canCallSpinSound = true;
	}

	protected override void Start()
	{
		base.Start();
		spikyAngVelZ = base.rigidbody.angularVelocity.z;
		updateAngVel = Vector3.zero;
		if (spinningEffect != null)
		{
			spinningPS = spinningEffect.GetComponent<ParticleSystem>();
			if (spinningPS != null)
			{
				spinningPS.enableEmission = false;
			}
		}
		StartCoroutine(WalkAround(moveDelay));
	}

	public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		base.WeaponAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
		switch (iTouchType)
		{
		case TouchType.OnBegan:
		{
			base.rigidbody.mass = 1f;
			GetComponent<SphereCollider>().material = noneMat;
			Vector3 localScale = base.transform.localScale;
			localScale.x = Mathf.Abs(localScale.x);
			base.transform.localScale = localScale;
			held = true;
			GHTool.StopAnimation(base.gameObject);
			spikyAngVelZ = base.rigidbody.angularVelocity.z;
			if (base.transform.position.x < PlayScene.instance.GetBossBodyTransform().position.x)
			{
				rightOfBoss = false;
			}
			else
			{
				rightOfBoss = true;
			}
			break;
		}
		case TouchType.OnEnded:
			held = false;
			greatestAV = spikyAngVelZ;
			break;
		default:
			if (canCallSpinSound)
			{
				canCallSpinSound = false;
				float delay = 1f - Mathf.Abs(spikyAngVelZ) / fullyChargedLvl * 0.8f;
				StartCoroutine(PlaySpinningSound(delay));
			}
			if (rightOfBoss)
			{
				spikyAngVelZ += pickupSpeed;
			}
			else
			{
				spikyAngVelZ -= pickupSpeed;
			}
			if (Mathf.Abs(spikyAngVelZ) > fullyChargedLvl)
			{
				if (spikyAngVelZ > 0f)
				{
					spikyAngVelZ = fullyChargedLvl;
				}
				else
				{
					spikyAngVelZ = 0f - fullyChargedLvl;
				}
			}
			updateAngVel.z = spikyAngVelZ;
			if (!base.rigidbody.isKinematic)
			{
				base.rigidbody.angularVelocity = updateAngVel;
			}
			if (Mathf.Abs(spikyAngVelZ) == fullyChargedLvl)
			{
				spinningPS.enableEmission = true;
			}
			else
			{
				spinningPS.enableEmission = false;
			}
			break;
		}
		if (!isSpinning && Mathf.Abs(base.rigidbody.angularVelocity.z) > getUpBufferZone)
		{
			GHTool.SwitchImageTo(base.gameObject, spinningImage);
			isSpinning = true;
		}
	}

	protected IEnumerator PlaySpinningSound(float delay)
	{
		yield return new WaitForSeconds(delay);
		GHTool.PlaySound(soundSpinning, base.transform.position);
		canCallSpinSound = true;
	}

	protected override void Update()
	{
		base.Update();
		if (isSpinning && Mathf.Abs(base.rigidbody.angularVelocity.z) < getUpBufferZone)
		{
			spinningPS.enableEmission = false;
			GHTool.SwitchImageTo(base.gameObject, nonSpinningImage1);
			isSpinning = false;
		}
		if (held || isSpinning)
		{
			return;
		}
		float num = Vector3.Distance(PlayScene.instance.GetBossBodyTransform().position, base.transform.position);
		if (toClose)
		{
			if (num > toCloseDis)
			{
				GHTool.SwitchImageTo(base.gameObject, nonSpinningImage1);
				toClose = false;
			}
		}
		else if (num < toCloseDis)
		{
			GHTool.SwitchImageTo(base.gameObject, nonSpinningImage2);
			if (Random.value > 0.6f)
			{
				GHTool.PlaySound(soundGrowl, base.transform.position);
			}
			toClose = true;
		}
		Vector3 iPosition = new Vector3(0f, 1f, 0f);
		if ((double)Mathf.Abs(base.rigidbody.rotation.z) < 0.02)
		{
			GHTool.RotateTo(base.gameObject, iPosition, 0f);
		}
		else
		{
			GHTool.RotateTo(base.gameObject, iPosition, 1f);
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (!held && isSpinning && iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			float num = spikyAngVelZ / fullyChargedLvl * baseForceRange;
			float num2 = 0f;
			float num3 = 0f;
			if (iCollision.gameObject.name == "BottomWall")
			{
				num2 = (0f - num) * base.rigidbody.mass * hitGroundMultiplier;
				base.rigidbody.AddForce(num2, 0f, 0f);
			}
			else if (iCollision.gameObject.name == "TopWall")
			{
				num2 = num * base.rigidbody.mass * hitGroundMultiplier;
				base.rigidbody.AddForce(num2, 0f, 0f);
			}
			else if (iCollision.gameObject.name == "RightWall")
			{
				num3 = (0f - num) * base.rigidbody.mass * hitGroundMultiplier;
				base.rigidbody.AddForce(0f, num3, 0f);
			}
			else if (iCollision.gameObject.name == "LeftWall")
			{
				num3 = num * base.rigidbody.mass * hitGroundMultiplier;
				base.rigidbody.AddForce(0f, num3, 0f);
			}
		}
		if (!(iCollision.gameObject.tag == GHConst.TAG_BODY_PART))
		{
			return;
		}
		if (isSpinning)
		{
			if (!held)
			{
				PlayScene.instance.GetBossBodyTransform().rigidbody.AddForce(0f, 1f * bossUpwardMulti, 0f);
				PlayScene.instance.GetBossBodyTransform().rigidbody.AddTorque(0f, 0f, 1f * bossTorqueMulti);
				GHTool.PlaySound(soundHit[0], base.transform.position);
				SendBossDamage(iCollision);
				if (!PlayScene.instance.GetBoss().IsBossDead())
				{
					updateAngVel.z = greatestAV;
					base.rigidbody.angularVelocity = updateAngVel;
				}
			}
			else
			{
				GHTool.PlaySound(soundHit[1], base.transform.position);
				float iCoinMultiplier = 0.05f;
				float iDamageMultiplier = 0.2f;
				SendBossDamage(iCollision, iCoinMultiplier, iDamageMultiplier);
			}
		}
		else if ((bool)iCollision.gameObject.GetComponent<WeaponScript>())
		{
			iCollision.gameObject.GetComponent<WeaponScript>().DestroyWeapon();
			GHTool.PlaySound(soundEating, base.transform.position);
		}
		else
		{
			GHTool.PlaySound(soundHit[1], base.transform.position);
			float iCoinMultiplier2 = 0.1f;
			float iDamageMultiplier2 = 0.3f;
			SendBossDamage(iCollision, iCoinMultiplier2, iDamageMultiplier2);
			Vector3 normalized = (PlayScene.instance.GetBossBodyTransform().position - base.transform.position).normalized;
			PlayScene.instance.GetBossBodyTransform().rigidbody.AddForce(normalized * standingForceAway);
		}
		if (!GameModel.instance.serverVars.isInReview && !GameModel.instance.BelowLevelToHaveBlood())
		{
			Vector3 point = iCollision.contacts[0].point;
			point.z = -0.7f;
			if (GameModel.IsRatedR() && explosionPSRROnBossPrefab[base.weaponLevelInInt] != null)
			{
				PlayScene.instance.InstantiateManagedGO(explosionPSRROnBossPrefab[base.weaponLevelInInt], point, Quaternion.identity);
			}
			else if (explosionPSOnBossPrefab[base.weaponLevelInInt] != null)
			{
				PlayScene.instance.InstantiateManagedGO(explosionPSOnBossPrefab[base.weaponLevelInInt], point, Quaternion.identity);
			}
		}
	}

	protected IEnumerator WalkAround(float iInterval)
	{
		while (true)
		{
			yield return new WaitForSeconds(iInterval);
			if (!held && !isSpinning)
			{
				GetComponent<SphereCollider>().material = heavyFrictionMat;
				base.rigidbody.mass = 25f;
				float dirX = Random.Range(-1f, 1f) * 100f * base.rigidbody.mass;
				Vector3 scale = base.transform.localScale;
				if ((double)dirX > 0.0)
				{
					scale.x = Mathf.Abs(scale.x);
				}
				else
				{
					scale.x = Mathf.Abs(scale.x) * -1f;
				}
				base.transform.localScale = scale;
				if (!toClose && (double)Random.value > 0.9)
				{
					GHTool.PlaySound(soundMeow, base.transform.position);
				}
				base.transform.rigidbody.AddForce(dirX, 0f, 0f);
			}
		}
	}
}
