using System;
using UnityEngine;

public class IceBlockDetonatableScript : DetonatableObjectScript
{
	public GameObject iceExplosionPS;

	public AudioClip explosionSound;

	public GameObject iceCubePrefab;

	public GameObject crack1;

	public GameObject crack2;

	public static int iceBlockLevel;

	private int MAX_HIT_POINTS = 5;

	private static int hitPoints = 5;

	private static float CDTimer;

	private int damageLvl;

	protected void Start()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
	}

	protected void OnDestroy()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Remove(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
	}

	protected void BossDeathHandler(bool iIsDramaticKill, BossID iBossID, WeaponID iWeaponID, BodyPart iBodyPart)
	{
		Explode();
	}

	public override void DetonateNow()
	{
		if (UnityEngine.Random.value < 0.7f && iceCubePrefab != null)
		{
			GameObject gameObject = PlayScene.instance.InstantiateManagedGO(iceCubePrefab, base.transform.position, Quaternion.identity);
			if (gameObject != null)
			{
				gameObject.rigidbody.AddForce(UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(3f, 7f), 0f, ForceMode.VelocityChange);
				gameObject.rigidbody.AddTorque(0f, 0f, UnityEngine.Random.Range(-5f, 5f), ForceMode.VelocityChange);
			}
		}
		if (!(Time.time - 1f > CDTimer))
		{
			return;
		}
		hitPoints--;
		CDTimer = Time.time;
		if (hitPoints % 2 != 0)
		{
			return;
		}
		damageLvl++;
		if (explosionSound != null)
		{
			GHTool.PlaySound(explosionSound);
		}
		if (iceCubePrefab != null)
		{
			for (int i = 0; i < damageLvl * 3; i++)
			{
				GameObject gameObject2 = PlayScene.instance.InstantiateManagedGO(iceCubePrefab, base.transform.position, Quaternion.identity);
				if (gameObject2 != null)
				{
					gameObject2.rigidbody.AddForce(UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(3f, 7f), 0f, ForceMode.VelocityChange);
					gameObject2.rigidbody.AddTorque(0f, 0f, UnityEngine.Random.Range(-5f, 5f), ForceMode.VelocityChange);
				}
			}
		}
		if (hitPoints <= 0)
		{
			Explode();
		}
		else if (iceBlockLevel == 3 && damageLvl == 1 && crack1 != null)
		{
			crack1.GetComponent<tk2dSprite>().color = Color.white;
		}
		else if (iceBlockLevel == 3 && damageLvl == 2 && crack2 != null)
		{
			crack2.GetComponent<tk2dSprite>().color = Color.white;
		}
	}

	protected void Explode()
	{
		hitPoints = MAX_HIT_POINTS;
		BossScript boss = PlayScene.instance.GetBoss();
		boss.changeEntireBossColour(Color.white, 2f, dontHealColourUntilNextDeath: true);
		boss.leftFoot.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Limited;
		boss.rightFoot.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Limited;
		boss.leftHand.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Limited;
		boss.rightHand.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Limited;
		boss.head.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Limited;
		if (iceExplosionPS != null)
		{
			UnityEngine.Object.Instantiate(iceExplosionPS, base.transform.position, Quaternion.identity);
		}
		UnityEngine.Object.Destroy(base.gameObject);
	}
}
