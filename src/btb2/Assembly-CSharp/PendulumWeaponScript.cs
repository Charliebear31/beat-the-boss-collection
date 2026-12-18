using System.Collections;
using UnityEngine;

public class PendulumWeaponScript : WeaponScript
{
	public float swingTime = 1f;

	public float wallHitDestroyTime = 1f;

	public float anchorDistance = 3f;

	public float shinkuTurnTime = 0.2f;

	public int shinkuHits = 4;

	public float[] swingAngleLevel = new float[2] { 75f, 80f };

	public AudioClip[] clockChime;

	public GameObject explosionPSOnWallRight;

	public GameObject wreckingBallRider;

	protected bool hasCollidedBoss;

	protected bool hasCollidedWall = true;

	protected bool wallRight;

	protected bool canDestroyOnWallHit;

	protected bool pausePendulum;

	protected float swingTimer = -1f;

	protected bool swingingRight = true;

	protected float swingAngle = 75f;

	protected Vector3 anchorPosition = Vector3.zero;

	public float[] shinkuChance = new float[2] { 0.1f, 0.25f };

	protected bool doShinku;

	protected bool shinkuActive;

	protected override void Start()
	{
		base.Start();
		anchorPosition = new Vector3(PlayScene.instance.mainCamera.transform.position.x, anchorDistance, theTransform.position.z);
		swingAngle = swingAngleLevel[base.weaponLevelInInt];
		if (shinkuChance[base.weaponLevelInInt] > Random.value)
		{
			doShinku = true;
		}
		if (swingingRight)
		{
			float num = swingTimer / swingTime * swingAngle;
			base.transform.RotateAround(anchorPosition, Vector3.forward, num - base.transform.rotation.eulerAngles.z);
			wallRight = false;
		}
		else
		{
			float num2 = (0f - swingTimer) / swingTime * swingAngle;
			base.transform.RotateAround(anchorPosition, Vector3.forward, num2 - base.transform.rotation.eulerAngles.z);
			swingTimer = swingTime;
			wallRight = true;
		}
	}

	public void SetSwingRight(bool iRight)
	{
		swingingRight = iRight;
	}

	protected override void Update()
	{
		if (!pausePendulum)
		{
			if (swingingRight)
			{
				swingTimer += Time.deltaTime;
				if (swingTimer >= swingTime)
				{
					DestroyWeapon();
				}
				float num = swingTimer / swingTime * swingAngle;
				base.transform.RotateAround(anchorPosition, Vector3.forward, num - base.transform.rotation.eulerAngles.z);
			}
			else
			{
				swingTimer -= Time.deltaTime;
				if (swingTimer <= 0f - swingTime)
				{
					DestroyWeapon();
				}
				float num2 = swingTimer / swingTime * swingAngle;
				base.transform.RotateAround(anchorPosition, Vector3.forward, num2 - base.transform.rotation.eulerAngles.z);
			}
		}
		if ((wallRight && theTransform.position.x > 0f) || (!wallRight && theTransform.position.x < 0f))
		{
			hasCollidedWall = false;
		}
	}

	protected virtual void OnTriggerEnter(Collider iCollider)
	{
		GameObject gameObject = null;
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollidedBoss)
		{
			hasCollidedBoss = true;
			if (doShinku)
			{
				StartCoroutine(Shinku(iCollider));
				shinkuActive = true;
				return;
			}
			gameObject = GetExplosionPrefabOnBoss();
			GHTool.PlaySound(collideBossSounds, PlayScene.instance.GetBossBodyTransform().position);
			GHTool.PlaySound(clockChime, iCollider.transform.position);
			hasCollidedBoss = true;
			if (swingingRight)
			{
				PlayScene.instance.GetBossBodyTransform().rigidbody.AddForce(new Vector3(10f, 10f, 0f), ForceMode.VelocityChange);
				PlayScene.instance.GetBossBodyTransform().rigidbody.AddTorque(new Vector3(0f, 0f, -1000f), ForceMode.VelocityChange);
			}
			else
			{
				PlayScene.instance.GetBossBodyTransform().rigidbody.AddForce(new Vector3(-10f, 10f, 0f), ForceMode.VelocityChange);
				PlayScene.instance.GetBossBodyTransform().rigidbody.AddTorque(new Vector3(0f, 0f, 1000f), ForceMode.VelocityChange);
			}
			SendBossDamage(iCollider);
		}
		if (gameObject != null)
		{
			GameObject gameObject2 = PlayScene.instance.InstantiateManagedGO(gameObject, theTransform.position, Quaternion.identity);
			gameObject2.transform.parent = base.gameObject.transform;
		}
	}

	private IEnumerator Shinku(Collider iCollider)
	{
		base.gameObject.AddComponent<FixedJoint>().connectedBody = PlayScene.instance.GetBossBodyTransform().rigidbody;
		int hits = 0;
		Vector3 orgPos = base.transform.position;
		BossScript boss = PlayScene.instance.GetBoss();
		GameObject explosionPrefab = GetExplosionPrefabOnBoss();
		if (explosionPrefab != null)
		{
			GameObject chimePS = PlayScene.instance.InstantiateManagedGO(explosionPrefab, theTransform.position, Quaternion.identity);
			chimePS.transform.parent = base.gameObject.transform;
		}
		while (hits < shinkuHits)
		{
			if (swingingRight)
			{
				PlayScene.instance.GetBossBodyTransform().rigidbody.AddForce(new Vector3(10f, 0f, 0f), ForceMode.VelocityChange);
			}
			else
			{
				PlayScene.instance.GetBossBodyTransform().rigidbody.AddForce(new Vector3(-10f, 0f, 0f), ForceMode.VelocityChange);
			}
			if (clockChime.Length == shinkuHits)
			{
				GHTool.PlaySound(clockChime[hits], iCollider.transform.position);
			}
			else
			{
				GHTool.PlaySound(clockChime, iCollider.transform.position);
			}
			GHTool.PlaySound(collideBossSounds, iCollider.transform.position);
			boss.AttackBoss(damage[base.weaponLevelInInt] / 3f, coinsPerHit[base.weaponLevelInInt] / 3f, woundID, weaponID, iCollider.GetComponent<BodyPart>());
			hits++;
			if (hits != shinkuHits)
			{
				swingingRight = !swingingRight;
				yield return new WaitForSeconds(shinkuTurnTime / 4f);
				swingingRight = !swingingRight;
				yield return new WaitForSeconds(shinkuTurnTime);
			}
		}
		Object.Destroy(base.gameObject.GetComponent<FixedJoint>());
		if (swingingRight)
		{
			PlayScene.instance.GetBossBodyTransform().rigidbody.AddForce(new Vector3(10f, 10f, 0f), ForceMode.VelocityChange);
			PlayScene.instance.GetBossBodyTransform().rigidbody.AddTorque(new Vector3(0f, 0f, -1000f), ForceMode.VelocityChange);
		}
		else
		{
			PlayScene.instance.GetBossBodyTransform().rigidbody.AddForce(new Vector3(-10f, 10f, 0f), ForceMode.VelocityChange);
			PlayScene.instance.GetBossBodyTransform().rigidbody.AddTorque(new Vector3(0f, 0f, 1000f), ForceMode.VelocityChange);
		}
		shinkuActive = false;
		yield return null;
	}
}
