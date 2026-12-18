using System.Collections;
using UnityEngine;

public class KamikazeWeaponScript : WeaponScript
{
	public GameObject hamster;

	public AudioClip hamsterSound;

	protected AudioSource hamsterSoundClip;

	private bool hasHitBoss;

	private bool hasHitWall;

	private bool collideOnWall;

	private bool timerStarted;

	private const float WALL_COLLIDE_TIMER = 0.2f;

	public virtual void sendHamster()
	{
		if (hamster != null)
		{
			hamster.SetActive(value: true);
			hamsterSoundClip = SoundManager.instance.PlaySound(hamsterSound, base.gameObject.transform.position);
		}
	}

	public void OnTriggerEnter(Collider iCollider)
	{
		GameObject iExplosionPrefab = null;
		bool flag = false;
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasHitBoss)
		{
			iExplosionPrefab = GetExplosionPrefabOnBoss();
			SoundManager.instance.PlaySound(collideBossSounds, base.gameObject.transform.position);
			SendBossDamage(iCollider);
			flag = true;
			hasHitBoss = true;
		}
		else if (iCollider.gameObject.tag == GHConst.TAG_WALL && !hasHitWall)
		{
			if (!collideOnWall && !timerStarted)
			{
				timerStarted = true;
				StartCoroutine(StartWallCollideTimer());
			}
			if (collideOnWall)
			{
				iExplosionPrefab = GetExplosionPrefabOnWall();
				SoundManager.instance.PlaySound(collideWallSounds, base.gameObject.transform.position);
				flag = true;
				hasHitWall = true;
			}
		}
		if (flag)
		{
			DoExplosion(iExplosionPrefab, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.gameObject.transform.position);
			if (remainPrefabs.Length > 0)
			{
				CreateRemains(iCollider.gameObject, iCollider.transform.position, remainPrefabs[0]);
			}
			if (hamsterSoundClip != null)
			{
				hamsterSoundClip.Stop();
			}
			PlayScene.instance.mainCameraScript.shakeCamera(0.115f, 0.015f);
			DestroyWeapon();
		}
	}

	protected IEnumerator StartWallCollideTimer()
	{
		yield return new WaitForSeconds(0.2f);
		collideOnWall = true;
	}
}
