using System.Collections;
using UnityEngine;

public class BananaWeaponScript : WeaponScript
{
	public bool showPSOnWall;

	public float velocityToExplode = 2f;

	private bool exploded;

	public float StickPercent = 0.5f;

	public GameObject bananaStickPrefab;

	public GameObject bananaGroundPrefab;

	private GameObject bananaStick;

	private GameObject bananaGround;

	public string HardBanana;

	public GameObject[] explosionPS = new GameObject[2];

	private bool isDick;

	protected override void Start()
	{
		base.Start();
		bananaStick = WeaponManagerHandler.InstantiateWeapon(bananaStickPrefab, isPermanent: false);
		bananaStick.active = false;
		bananaGround = WeaponManagerHandler.InstantiateWeapon(bananaGroundPrefab, isPermanent: false);
		bananaGround.active = false;
	}

	protected override void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		Vector3 iPosition2 = iPosition;
		if (explosionPSInFrontOfBoss)
		{
			iPosition2.z = -0.7f;
		}
		if (iExplosionPrefab != null)
		{
			PlayScene.instance.InstantiateManagedGO(iExplosionPrefab, iPosition2, Quaternion.identity);
		}
		GHTool.PlaySound(explosionSounds, iPosition);
		if (!(explosionForce > 1f))
		{
			return;
		}
		Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if (!(collider == null) && collider.rigidbody != null)
			{
				collider.rigidbody.AddExplosionForce(iForce, iPosition, iRadius, iUpwardMult);
			}
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (exploded)
		{
			return;
		}
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (!(sqrMagnitude >= velocityToExplode))
		{
			return;
		}
		exploded = true;
		if (collision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (Random.value < StickPercent)
			{
				bananaStick.active = true;
				bananaStick.transform.position = base.transform.position;
				if (Random.value > 0.8f)
				{
					SendBossDamage(collision, iCanSetExpression: false);
					if (!PlayScene.instance.GetBoss().IsBossDead())
					{
						PlayScene.instance.GetBoss().SetBossExpressionWithSound(BossExpression.Sad, BossSound.Ah);
					}
				}
				else
				{
					SendBossDamage(collision);
				}
			}
			else
			{
				SendBossDamage(collision);
				if (GameModel.IsRatedR() && Random.value < StickPercent && !BananaWeaponManager.hasBananaDick)
				{
					BananaWeaponManager.hasBananaDick = true;
					Object.Destroy(base.collider);
					base.transform.parent = PlayScene.instance.GetBossBodyTransform();
					Quaternion identity = Quaternion.identity;
					base.transform.rotation = identity;
					HingeJoint hingeJoint = base.gameObject.AddComponent<HingeJoint>();
					hingeJoint.axis = Vector3.forward;
					if ((double)Random.value > 0.3)
					{
						Vector3 anchor = new Vector3(0.1f, 0f, 0f);
						hingeJoint.anchor = anchor;
						Vector3 localPosition = new Vector3(-0.1f, -0.08f, -0.05f);
						base.transform.localPosition = localPosition;
					}
					else
					{
						Vector3 anchor2 = new Vector3(0f, 0.09f, 0f);
						hingeJoint.anchor = anchor2;
						Vector3 localPosition2 = new Vector3(0f, -0.2f, -0.05f);
						base.transform.localPosition = localPosition2;
						hingeJoint.useLimits = true;
						JointLimits limits = hingeJoint.limits;
						limits.max = 110f;
						limits.min = 180f;
						limits.maxBounce = 1f;
						limits.minBounce = 1f;
						hingeJoint.limits = limits;
						GHTool.SwitchImageTo(base.gameObject, HardBanana);
					}
					hingeJoint.connectedBody = PlayScene.instance.GetBossBodyTransform().rigidbody;
					isDick = true;
					StartCoroutine(DelayDestroy(20f));
				}
			}
		}
		if (collision.gameObject.tag == GHConst.TAG_WALL)
		{
			bananaGround.active = true;
			bananaGround.transform.position = base.transform.position;
		}
		DoExplosion(explosionPS[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.transform.position);
		if (bananaStick.active || bananaGround.active)
		{
			DestroyWeapon();
		}
		else if (!isDick)
		{
			Object.Destroy(base.collider);
			StartCoroutine(DelayDestroy(2f));
		}
	}

	protected override void OnDestroy()
	{
		DestroyWeapon();
		base.OnDestroy();
	}

	public override void DestroyWeapon()
	{
		if (isDick)
		{
			BananaWeaponManager.hasBananaDick = false;
		}
		if (bananaStick != null && !bananaStick.activeSelf)
		{
			Object.Destroy(bananaStick);
		}
		if (bananaGround != null && !bananaGround.activeSelf)
		{
			Object.Destroy(bananaGround);
		}
		base.DestroyWeapon();
	}

	protected IEnumerator DelayDestroy(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		DestroyWeapon();
	}
}
