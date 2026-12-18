using UnityEngine;

public class WreckingBallWeaponScript : WeaponScript
{
	public float swingTime = 1f;

	public float anchorDistance = 3f;

	public float[] swingAngleLevel = new float[2] { 75f, 80f };

	public float hitCoolDownTime = 0.2f;

	public float[] riderChance = new float[2] { 0f, 0.5f };

	public AudioClip wreckingBallMusic;

	public GameObject explosionPSOnWallRight;

	public GameObject wreckingBallRider;

	protected bool hasCollidedBoss = true;

	protected bool hasCollidedWall;

	protected bool wallRight;

	protected float swingTimer = -1f;

	protected bool swingingRight = true;

	protected float swingAngle = 75f;

	protected int swingCount;

	protected Vector3 anchorPosition = Vector3.zero;

	protected override void Start()
	{
		base.Start();
		anchorPosition = new Vector3(0f, anchorDistance, theTransform.position.z);
		swingAngle = swingAngleLevel[base.weaponLevelInInt];
		if (Random.value < riderChance[base.weaponLevelInInt])
		{
			SoundManager.instance.PlaySound(wreckingBallMusic, Vector3.zero);
		}
		else
		{
			wreckingBallRider.SetActive(value: false);
		}
		if (Random.value <= 0.5f)
		{
			swingingRight = false;
		}
		else
		{
			swingingRight = true;
		}
		if (swingingRight)
		{
			float num = swingTimer / swingTime * swingAngle;
			base.transform.RotateAround(anchorPosition, Vector3.forward, num - base.transform.rotation.eulerAngles.z);
			wallRight = false;
		}
		else
		{
			float num2 = swingTimer / swingTime * swingAngle;
			base.transform.RotateAround(anchorPosition, Vector3.forward, num2 - base.transform.rotation.eulerAngles.z);
			swingTimer = swingTime;
			wallRight = true;
		}
	}

	protected override void Update()
	{
		if (swingingRight)
		{
			swingTimer += Time.deltaTime;
			if (swingTimer >= swingTime)
			{
				swingingRight = false;
				swingTimer = swingTime;
				swingCount++;
			}
			float num = swingTimer / swingTime * swingAngle;
			base.transform.RotateAround(anchorPosition, Vector3.forward, num - base.transform.rotation.eulerAngles.z);
		}
		else
		{
			swingTimer -= Time.deltaTime;
			if (swingTimer <= 0f - swingTime)
			{
				swingingRight = true;
				swingTimer = 0f - swingTime;
				if (GetExplosionPrefabOnWall() != null)
				{
					PlayScene.instance.InstantiateManagedGO(GetExplosionPrefabOnWall(), base.transform.position, base.transform.rotation);
				}
			}
			float num2 = swingTimer / swingTime * swingAngle;
			base.transform.RotateAround(anchorPosition, Vector3.forward, num2 - base.transform.rotation.eulerAngles.z);
		}
		if ((wallRight && theTransform.position.x > 0f) || (!wallRight && theTransform.position.x < 0f))
		{
			hasCollidedWall = false;
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		GameObject gameObject = null;
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollidedBoss)
		{
			gameObject = GetExplosionPrefabOnBoss();
			SoundManager.instance.PlaySound(collideBossSounds, iCollision.transform.position);
			hasCollidedBoss = true;
			SendBossDamage(iCollision);
		}
		else if ((iCollision.gameObject.tag == GHConst.TAG_WALL || doWallExplosionOnOthers) && !hasCollidedWall && ((theTransform.position.x < 0f && !wallRight) || (theTransform.position.x > 0f && wallRight)))
		{
			if (theTransform.position.x < 0f)
			{
				wallRight = true;
				gameObject = GetExplosionPrefabOnWall();
			}
			else
			{
				wallRight = false;
				gameObject = explosionPSOnWallRight;
			}
			SoundManager.instance.PlaySound(collideWallSounds, iCollision.transform.position);
			hasCollidedBoss = false;
			hasCollidedWall = true;
		}
		if (gameObject != null)
		{
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			if (remainPrefabs.Length > 0)
			{
				CreateRemains(iCollision.gameObject, iCollision.transform.position, remainPrefabs[Random.Range(0, remainPrefabs.Length)]);
			}
		}
	}
}
