using System.Collections;
using UnityEngine;

public class SantaSleighWeaponScript : WeaponScript
{
	public GameObject sittingSanta;

	public GameObject wavingSanta;

	public GameObject wavingSantaArm;

	public float waveTime = 0.2f;

	public float wavingAngle = 15f;

	public AudioClip santaSound;

	public float wallCollisionTimer = 0.4f;

	private bool hasHitBoss;

	private bool hasHitWall;

	private bool collideOnWall;

	private bool timerStarted;

	public virtual void enableWavingSanta()
	{
		if (santaSound != null)
		{
			GHTool.PlaySound(santaSound, base.gameObject.transform.position);
		}
		if (sittingSanta != null && wavingSanta != null)
		{
			sittingSanta.SetActive(value: false);
			wavingSanta.SetActive(value: true);
			StartCoroutine("WaveRight", waveTime);
		}
	}

	private IEnumerator WaveRight(float sleep)
	{
		if (wavingSantaArm != null)
		{
			yield return new WaitForSeconds(sleep);
			Vector3 wavingSantaArmAngle = new Vector3(0f, 0f, wavingAngle);
			Quaternion LocRot = Quaternion.identity;
			LocRot.eulerAngles = wavingSantaArmAngle;
			GHTool.RotateTo(wavingSantaArm, LocRot.eulerAngles, waveTime);
			StartCoroutine("WaveLeft", waveTime);
		}
	}

	private IEnumerator WaveLeft(float sleep)
	{
		if (wavingSantaArm != null)
		{
			yield return new WaitForSeconds(sleep);
			Vector3 wavingSantaArmAngle = new Vector3(0f, 0f, 0f - wavingAngle);
			Quaternion LocRot = Quaternion.identity;
			LocRot.eulerAngles = wavingSantaArmAngle;
			GHTool.RotateTo(wavingSantaArm, LocRot.eulerAngles, waveTime);
			StartCoroutine("WaveRight", waveTime);
		}
	}

	public void OnTriggerEnter(Collider iCollider)
	{
		GameObject iExplosionPrefab = null;
		bool flag = false;
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasHitBoss)
		{
			iExplosionPrefab = GetExplosionPrefabOnBoss();
			GHTool.PlaySound(collideBossSounds, base.gameObject.transform.position);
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
				GHTool.PlaySound(collideWallSounds, base.gameObject.transform.position);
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
			PlayScene.instance.mainCameraScript.shakeCamera(0.115f, 0.015f);
			DestroyWeapon();
		}
	}

	protected IEnumerator StartWallCollideTimer()
	{
		yield return new WaitForSeconds(wallCollisionTimer);
		collideOnWall = true;
	}
}
