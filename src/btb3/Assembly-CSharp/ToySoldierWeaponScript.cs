using System.Collections;
using UnityEngine;

public class ToySoldierWeaponScript : WeaponScript
{
	private BossScript boss;

	public GameObject image;

	public GameObject firePS;

	public Transform muzzle;

	public float shotRate;

	public float kickBack;

	public float bulletForce;

	public AudioClip shotSound;

	private bool faceRight;

	protected override void Start()
	{
		base.Start();
		Quaternion identity = Quaternion.identity;
		base.transform.rotation = identity;
		if (!boss)
		{
			boss = PlayScene.instance.GetCurrentBoss();
		}
		if (boss.bodyTransform.position.x >= base.transform.position.x)
		{
			faceRight = true;
			if (image.transform.localScale.x < 0f)
			{
				Flip();
			}
		}
		else
		{
			faceRight = false;
			if (image.transform.localScale.x > 0f)
			{
				Flip();
			}
		}
		StartCoroutine(Shoot());
	}

	protected override void Update()
	{
		base.Update();
		if (!boss)
		{
			boss = PlayScene.instance.GetCurrentBoss();
		}
		if (boss.bodyTransform.position.x >= base.transform.position.x)
		{
			faceRight = true;
			if (image.transform.localScale.x < 0f)
			{
				Flip();
			}
		}
		else
		{
			faceRight = false;
			if (image.transform.localScale.x > 0f)
			{
				Flip();
			}
		}
	}

	private void Flip()
	{
		Vector3 localScale = image.transform.localScale;
		localScale.x *= -1f;
		image.transform.localScale = localScale;
	}

	protected IEnumerator Shoot()
	{
		yield return new WaitForSeconds(1f);
		while (true)
		{
			if (!boss)
			{
				boss = PlayScene.instance.GetCurrentBoss();
			}
			yield return new WaitForSeconds(shotRate);
			if (!boss.IsBossDead())
			{
				Quaternion identity = Quaternion.identity;
				float num = 1f;
				if (!faceRight)
				{
					Vector3 eulerAngles = identity.eulerAngles;
					eulerAngles.z = 180f;
					identity.eulerAngles = eulerAngles;
					num = -1f;
				}
				SoundManager.instance.PlaySound(shotSound, muzzle.position, 0.5f);
				Object.Instantiate(firePS, muzzle.position, identity);
				GetComponent<Rigidbody>().AddTorque(num * Vector3.forward * kickBack);
				if (Random.value > 0.5f)
				{
					boss.bodyTransform.GetComponent<Rigidbody>().AddForce(num * Vector3.right * bulletForce);
				}
				else
				{
					boss.headTransform.GetComponent<Rigidbody>().AddForce(num * Vector3.right * bulletForce);
				}
				SendBossDamage(boss.head);
			}
		}
	}
}
