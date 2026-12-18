using System.Collections;
using UnityEngine;

public class AirTroopWeaponScript : WeaponScript
{
	public float downForce;

	public float sideForce;

	public float betweenPush;

	public GameObject gunJoint;

	public float shotRate;

	public AudioClip shotSound;

	public GameObject firePS;

	public Transform muzzle;

	public float bulletForce;

	public float fireRate;

	private float wallBuffer = 0.5f;

	private bool pushRight;

	private BossScript boss;

	protected override void Start()
	{
		base.Start();
		float num = ((!GameModel.IsIPad()) ? 1f : 1.3333334f);
		Vector3 position = base.transform.position;
		position.y = num + wallBuffer;
		base.transform.position = position;
		base.transform.rotation = Quaternion.identity;
		if ((double)Random.value > 0.5)
		{
			pushRight = true;
		}
		else
		{
			pushRight = false;
		}
		StartCoroutine(FloatDown());
		StartCoroutine(Shoot());
	}

	protected override void Update()
	{
		base.Update();
		if (!boss)
		{
			boss = PlayScene.instance.GetCurrentBoss();
		}
		Vector3 position = gunJoint.transform.position;
		Vector3 position2 = boss.headTransform.position;
		Vector3 localScale = base.transform.localScale;
		localScale.x = 1f;
		base.transform.localScale = localScale;
		Vector3 forward = position2 - position;
		Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		Vector3 eulerAngles = rotation.eulerAngles;
		if (position2.x > position.x)
		{
			eulerAngles.z = 360f - eulerAngles.z;
			rotation.eulerAngles = eulerAngles;
			gunJoint.transform.rotation = rotation;
			localScale.x = -1f;
			base.transform.localScale = localScale;
		}
		else
		{
			gunJoint.transform.rotation = rotation;
		}
	}

	protected IEnumerator FloatDown()
	{
		if (pushRight)
		{
			GetComponent<Rigidbody>().AddTorque(Vector3.forward * sideForce / 2f);
		}
		else
		{
			GetComponent<Rigidbody>().AddTorque(Vector3.back * sideForce / 2f);
		}
		pushRight = !pushRight;
		while (true)
		{
			GetComponent<Rigidbody>().angularVelocity = Vector3.zero;
			if (pushRight)
			{
				GetComponent<Rigidbody>().AddTorque(Vector3.forward * sideForce);
			}
			else
			{
				GetComponent<Rigidbody>().AddTorque(Vector3.back * sideForce);
			}
			pushRight = !pushRight;
			GetComponent<Rigidbody>().AddForce(Vector3.down * downForce);
			yield return new WaitForSeconds(betweenPush);
		}
	}

	protected IEnumerator Shoot()
	{
		yield return new WaitForSeconds(fireRate);
		while (true)
		{
			if (!boss)
			{
				boss = PlayScene.instance.GetCurrentBoss();
			}
			yield return new WaitForSeconds(shotRate);
			if (!boss.IsBossDead())
			{
				Vector3 vector = boss.headTransform.position - gunJoint.transform.position;
				vector.z = 0f;
				Quaternion rotation = gunJoint.transform.rotation;
				if (vector.x > 0f)
				{
					Vector3 eulerAngles = rotation.eulerAngles;
					eulerAngles.z = 360f - eulerAngles.z;
					rotation.eulerAngles = eulerAngles;
				}
				SoundManager.instance.PlaySound(shotSound, muzzle.position, 0.5f);
				GameObject gameObject = Object.Instantiate(firePS, muzzle.position, Quaternion.identity);
				gameObject.transform.parent = muzzle;
				gameObject.transform.rotation = rotation;
				float num = 1f;
				if (vector.x < 0f)
				{
					num = -1f;
				}
				if (Random.value > 0.5f)
				{
					boss.bodyTransform.GetComponent<Rigidbody>().AddForce(num * Vector3.right * bulletForce);
				}
				else
				{
					boss.headTransform.GetComponent<Rigidbody>().AddForce(num * Vector3.right * bulletForce);
				}
				SendBossDamage(boss.head);
				Vector3 position = boss.body.transform.position;
				position.x -= Random.Range(-0.3f, 0.3f);
				position.y -= Random.Range(-0.3f, 0.3f);
				DoExplosion(position);
			}
		}
	}
}
