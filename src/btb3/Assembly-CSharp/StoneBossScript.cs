using System;
using UnityEngine;

public class StoneBossScript : MonoBehaviour
{
	public GameObject rockExplosionPS;

	public AudioClip rockExplosionSound;

	protected virtual void Start()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
	}

	protected virtual void OnDestroy()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Remove(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
	}

	protected virtual void BossDeathHandler(bool iIsDramaticKill, WeaponID iWeaponID, BodyPart iBodyPart, bool iHadCrown)
	{
		Explode();
	}

	protected void Explode()
	{
		BossScript boss = PlayScene.instance.GetBoss();
		boss.changeEntireBossColour(Color.white, 2f, dontHealColourUntilNextDeath: true);
		boss.leftFoot.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Limited;
		boss.rightFoot.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Limited;
		boss.leftHand.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Limited;
		boss.rightHand.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Limited;
		boss.head.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Limited;
		SoundManager.instance.PlaySound(rockExplosionSound);
		if (rockExplosionPS != null)
		{
			UnityEngine.Object.Instantiate(rockExplosionPS, base.transform.position, Quaternion.identity);
		}
		UnityEngine.Object.Destroy(base.gameObject);
	}
}
