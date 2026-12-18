using System.Collections;
using UnityEngine;

public class ScaryLanternWeaponScript : WeaponScript
{
	private const float WALL_COLLIDE_TIMER = 0.2f;

	public GameObject pumpkinChunkPrefab;

	public ParticleSystem smokeEffect;

	public int smallPumpkinsToSpawn = 5;

	private bool hasHitBoss;

	private bool hasHitWall;

	private bool collideOnWall;

	private bool timerStarted;

	protected override void Start()
	{
		base.Start();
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
			Debug.Log("Hit wall: " + iCollider.gameObject.name + " " + base.gameObject.transform.position.ToString());
			if (!collideOnWall && !timerStarted)
			{
				Debug.Log("Starting Timer");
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
		}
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
		PlayScene.instance.mainCameraScript.shakeCamera(0.1f, 0.02f);
		if (pumpkinChunkPrefab != null)
		{
			GameObject gameObject = null;
			Vector3 iPosition3 = iPosition;
			iPosition3.z = -0.541f;
			for (int i = 0; i < smallPumpkinsToSpawn; i++)
			{
				gameObject = PlayScene.instance.InstantiateManagedGO(pumpkinChunkPrefab, iPosition3, Quaternion.identity);
			}
		}
		AddForceAndTorque(iForce, iTorque, iRadius, iUpwardMult, iPosition);
		if (smokeEffect != null)
		{
			smokeEffect.transform.parent = null;
			smokeEffect.enableEmission = false;
		}
		DestroyWeapon();
	}

	protected IEnumerator StartWallCollideTimer()
	{
		yield return new WaitForSeconds(0.2f);
		collideOnWall = true;
		Debug.Log("Timer Done");
	}
}
