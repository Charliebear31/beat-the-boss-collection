using System;
using System.Collections;
using UnityEngine;

public class ChargableWeaponScript : WeaponScript
{
	public float[] COOL_DOWN_RAPID_CLICK = new float[3] { 0.4f, 0.3f, 0.2f };

	public bool DESTROY_AFTER_EXPLOSION = true;

	public float canCollideTime;

	public GameObject PrefabPSWall;

	public bool autoAim = true;

	public bool homingEnabled;

	public float homingForce = 100f;

	public float homingMaximumSpeed = 2f;

	public float homingRotateSpeed = 500f;

	protected float weaponTimer;

	public int[] countPerLevel = new int[3] { 3, 4, 5 };

	public float[] chargedDamage = new float[3] { 1f, 1f, 1f };

	public float[] chargeTimeToNextLevel = new float[3] { 0.45f, 0.45f, 0.45f };

	public float[] chargeTime = new float[3] { 1f, 1f, 1f };

	public float[] waitTime = new float[2] { 0.5f, 2f };

	public GameObject[] chargedExplosion = new GameObject[3];

	public GameObject[] chargedPrefab = new GameObject[3];

	public GameObject[] chargingPrefab = new GameObject[3];

	public int chargeLevel;

	public float rotationSpeed = 10f;

	private float[] initialAngle = new float[3] { 120f, 90f, 72f };

	protected Transform goTransform;

	protected Vector3 _rotationpoint;

	protected bool _first = true;

	protected bool _ischarging = true;

	protected bool _islaunched;

	protected bool _charged;

	protected float _minchargetime = 0.15f;

	protected float _radius = 0.6f;

	protected float _angle;

	protected float _firstangle;

	public bool isCharging
	{
		get
		{
			return _ischarging;
		}
		set
		{
			_ischarging = value;
		}
	}

	public bool isLaunched
	{
		get
		{
			return _islaunched;
		}
		set
		{
			_islaunched = value;
		}
	}

	public Vector3 rotationPoint
	{
		get
		{
			return _rotationpoint;
		}
		set
		{
			_rotationpoint = value;
		}
	}

	public float minChargeTime => _minchargetime;

	public float Angle => _angle;

	public float firstAngle
	{
		get
		{
			return _firstangle;
		}
		set
		{
			_firstangle = value;
		}
	}

	protected override void Reset()
	{
		base.Reset();
		lastForever = false;
	}

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		goTransform = base.gameObject.transform;
		_rotationpoint = goTransform.position;
	}

	private IEnumerator EnableCollider()
	{
		yield return new WaitForSeconds(canCollideTime);
	}

	protected override void Update()
	{
		base.Update();
		weaponTimer += Time.deltaTime;
		if (_first && chargeLevel > 0)
		{
			_first = false;
			_angle = _firstangle - initialAngle[currentLevel] * (float)chargeLevel;
		}
		if (_ischarging)
		{
			float x = _radius * Mathf.Cos(_angle * (float)Math.PI / 180f) + _rotationpoint.x;
			float y = _radius * Mathf.Sin(_angle * (float)Math.PI / 180f) + _rotationpoint.y;
			_angle -= rotationSpeed;
			goTransform.position = new Vector3(x, y, -0.48f);
			if (_angle < -360f)
			{
				_angle += 360f;
			}
			_charged = true;
		}
		if (homingEnabled)
		{
			float num = homingForce * Time.deltaTime * base.gameObject.rigidbody.mass;
			base.gameObject.rigidbody.AddForce((bossBody.transform.position - base.gameObject.transform.position).normalized * num, ForceMode.Force);
			if (base.gameObject.rigidbody.velocity != Vector3.zero)
			{
				Quaternion to = Quaternion.LookRotation(base.gameObject.rigidbody.velocity, new Vector3(0f, 0f, -1f));
				to.x = 0f;
				to.y = 0f;
				base.gameObject.transform.rotation = Quaternion.Slerp(base.gameObject.transform.rotation, to, Time.deltaTime * homingRotateSpeed);
			}
			if (base.gameObject.rigidbody.velocity.sqrMagnitude > homingMaximumSpeed)
			{
				base.gameObject.rigidbody.velocity = base.gameObject.rigidbody.velocity.normalized * homingMaximumSpeed;
			}
		}
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
		float iDuration = timeToDestroy - 2f;
		StartCoroutine(HoverMissile(iDuration, aimPosition, force));
		_ischarging = false;
	}

	protected IEnumerator HoverMissile(float iDuration, Vector3 aimPosition, float force)
	{
		Vector3 initialTargetPosition2 = Vector3.zero;
		GameObject forceDrivingObject = base.gameObject;
		yield return new WaitForSeconds(0f);
		if (autoAim || aimPosition == Vector3.zero)
		{
			base.gameObject.layer = 11;
			Vector3 randomBossPosition = (bossHead.transform.position - bossBody.transform.position) * Random.value + bossBody.transform.position;
			initialTargetPosition2 = randomBossPosition - forceDrivingObject.transform.position;
		}
		else
		{
			initialTargetPosition2 = aimPosition - forceDrivingObject.transform.position;
		}
		forceDrivingObject.rigidbody.AddForce(initialTargetPosition2.normalized * initialForce * forceDrivingObject.rigidbody.mass);
		Quaternion rotation = Quaternion.LookRotation(initialTargetPosition2, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		forceDrivingObject.transform.rotation = rotation;
		GHUtility.PlaySound(creationSounds, base.transform.position);
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (collision.gameObject.tag == "Launcher")
		{
			return;
		}
		Vector3 position = base.transform.position;
		if (collision.gameObject.tag == "BodyPart" && !_ischarging)
		{
			position = (base.transform.position + collision.transform.position) / 2f;
			float num = damage[currentLevel];
			if (_charged)
			{
				num = chargedDamage[currentLevel];
			}
			SendBossDamage(collision);
			GHUtility.PlaySound(collideBossSounds, base.transform.position);
			DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position, collision.gameObject);
		}
		else if (collision.gameObject.tag == "Wall")
		{
			GHUtility.PlaySound(collideWallSounds, base.transform.position);
			DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position);
			MonoBehaviour.print("explode at wall:" + collision.gameObject.name);
		}
		if (willDetonateOtherObjects)
		{
			DetonateObject(collision.gameObject);
		}
		if (DESTROY_AFTER_EXPLOSION)
		{
			DestroyWeapon();
		}
	}

	protected IEnumerator MakeWeaponLight()
	{
		yield return new WaitForSeconds(0.1f);
		UnityEngine.Object.Destroy(base.gameObject.collider);
	}

	public void LaunchFireBall()
	{
		if (!_islaunched)
		{
			StartCoroutine(LaunchFireBallHelper());
		}
		_islaunched = true;
	}

	protected IEnumerator LaunchFireBallHelper()
	{
		base.gameObject.layer = 21;
		yield return new WaitForSeconds(Random.Range(waitTime[0], waitTime[1]));
		InitialLaunch(GameController.instance.currentBossRef.body.transform.position - base.transform.position, 10000f);
		_ischarging = false;
	}

	protected void SendBossDamage(Collider collision, float damagetodo)
	{
		BodyPart component = collision.gameObject.GetComponent<BodyPart>();
		new MessageAttackBoss(component, damagetodo, weaponType, woundType, coinsPerHit[currentLevel], criticalMultiplier);
	}
}
