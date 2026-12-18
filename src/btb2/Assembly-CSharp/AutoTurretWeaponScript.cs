using System.Collections;
using UnityEngine;

public class AutoTurretWeaponScript : WeaponScript
{
	public int Ammo = 100;

	protected int ammoRemain;

	public float AMMO_RELOAD_TIME = 2f;

	protected double updateTime = 0.03;

	public double startUpTime = 2.0;

	protected double timestamp;

	public double fireRate = 0.20000000298023224;

	protected double fireRateTimeStamp;

	protected bool directionflag;

	protected bool keepLooking;

	public GameObject Chassis;

	public GameObject Hinge;

	public GameObject fire1PS;

	public GameObject smokePS;

	public GameObject gunBarrel;

	public GameObject prefabToShoot;

	public float launchForce = 1000f;

	protected override void Start()
	{
		StartCoroutine(MinigunHelper());
	}

	protected override void Update()
	{
		base.Update();
		if (keepLooking && ammoRemain > 0)
		{
			if ((double)Time.fixedTime - timestamp > updateTime)
			{
				timestamp = Time.time;
				Vector3 forward = PlayScene.instance.GetCurrentBoss().head.transform.position - Chassis.transform.position;
				if (PlayScene.instance.GetCurrentBoss().head.transform.position.x > Chassis.transform.position.x && !directionflag)
				{
					Vector3 localScale = Chassis.transform.localScale;
					localScale.y *= -1f;
					Chassis.transform.localScale = localScale;
					directionflag = true;
				}
				else if (PlayScene.instance.GetCurrentBoss().head.transform.position.x < Chassis.transform.position.x && directionflag)
				{
					Vector3 localScale2 = Chassis.transform.localScale;
					localScale2.y *= -1f;
					Chassis.transform.localScale = localScale2;
					directionflag = false;
				}
				Quaternion to = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
				to.x = 0f;
				to.y = 0f;
				Hinge.transform.rotation = Quaternion.Slerp(Hinge.transform.rotation, to, 0.2f);
				if ((double)Time.fixedTime - fireRateTimeStamp > fireRate)
				{
					fireRateTimeStamp = Time.time;
					StartCoroutine(MinigunHelper());
					Vector3 vector = fire1PS.transform.position + fire1PS.transform.rotation * Vector3.up - fire1PS.transform.position;
					Vector3 position = fire1PS.transform.position;
					position.z = -0.54f;
					GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(prefabToShoot);
					gameObject.transform.rotation = fire1PS.transform.rotation;
					gameObject.GetComponent<WeaponScript>().InitWeaponScript(position, base.weaponLevelInInt);
					gameObject.rigidbody.AddForce(vector.normalized * launchForce, ForceMode.Acceleration);
					ammoRemain--;
				}
			}
		}
		else if ((double)Time.fixedTime - timestamp > startUpTime && ammoRemain == 0)
		{
			timestamp = Time.time;
			keepLooking = true;
			StartCoroutine(MinigunHelper());
		}
	}

	protected virtual void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		Vector3 zero = Vector3.zero;
		zero = iLaunchVector;
		iWeaponScript.rigidbody.AddForce(zero.normalized * iLaunchForce, ForceMode.Acceleration);
		Quaternion rotation = Quaternion.LookRotation(zero, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		iWeaponScript.transform.rotation = rotation;
	}

	private IEnumerator MinigunHelper()
	{
		if (ammoRemain <= 2)
		{
			if (fire1PS != null)
			{
				fire1PS.GetComponent<ParticleEmitter>().emit = false;
			}
			if (smokePS != null)
			{
				smokePS.GetComponent<ParticleEmitter>().emit = false;
			}
			if (gunBarrel != null)
			{
				gunBarrel.GetComponent<GHSpriteAnimationScript>().AnimationRate = 0.3f;
			}
			GetComponent<AutoShakeScript>().shakeFlag = false;
			float duration = AMMO_RELOAD_TIME;
			yield return new WaitForSeconds(duration);
			ammoRemain = Ammo;
		}
		else
		{
			if (fire1PS != null)
			{
				fire1PS.GetComponent<ParticleEmitter>().emit = true;
			}
			if (smokePS != null)
			{
				smokePS.GetComponent<ParticleEmitter>().emit = true;
			}
			if (gunBarrel != null)
			{
				gunBarrel.GetComponent<GHSpriteAnimationScript>().AnimationRate = 0.07f;
			}
			GetComponent<AutoShakeScript>().shakeFlag = true;
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
	}
}
