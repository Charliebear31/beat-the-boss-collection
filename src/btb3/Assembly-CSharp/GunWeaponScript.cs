using UnityEngine;

public class GunWeaponScript : WeaponScript
{
	public bool destroyOnCollision;

	public bool bloodOnCamera;

	public bool bulletHoles = true;

	public float bulletChance = 0.3f;

	public float[] chanceToSeverLimbsOnHit = new float[2];

	public GameObject trailPS;

	protected GameObject trailPSGO;

	protected Rigidbody thePhysics;

	protected override void Start()
	{
		base.Start();
		thePhysics = GetComponent<Rigidbody>();
		if (trailPS != null)
		{
			trailPSGO = Object.Instantiate(trailPS, theTransform.position, theTransform.localRotation);
			if (trailPSGO != null)
			{
				trailPSGO.transform.parent = theTransform;
			}
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (!hasCollided)
		{
			GameObject gameObject = null;
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				gameObject = GetExplosionPrefabOnBoss();
				SoundManager.instance.PlaySound(collideBossSounds, iCollision.transform.position, 0.35f);
				SendBossDamage(iCollision);
			}
			else if (iCollision.gameObject.tag == GHConst.TAG_WALL || doWallExplosionOnOthers)
			{
				gameObject = GetExplosionPrefabOnWall();
				SoundManager.instance.PlaySound(collideWallSounds, iCollision.transform.position, 0.35f);
			}
			else
			{
				gameObject = GetExplosionPrefabOnWall();
				SoundManager.instance.PlaySound(collideWallSounds, iCollision.transform.position, 0.35f);
			}
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			if (remainPrefabs.Length > 0)
			{
				CreateRemains(iCollision.gameObject, iCollision.transform.position, remainPrefabs[Random.Range(0, remainPrefabs.Length)]);
			}
		}
		hasCollided = true;
		if (!bloodOnCamera || !GameModel.IsRatedR() || iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
		}
		if (GameModel.IsRatedR() && iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
			if (GameModel.IsRatedR() && currentBoss != null && !currentBoss.IsBossDead() && bulletHoles && Random.value < bulletChance)
			{
				currentBoss.addBulletHole(iCollision.gameObject);
			}
			if (!iCollision.gameObject.name.Contains("head") && Random.value < chanceToSeverLimbsOnHit[base.weaponLevelInInt])
			{
				if (iCollision.gameObject.name.Contains("body"))
				{
					float value = Random.value;
					BodyPartType bodyType = BodyPartType.LeftFoot;
					if (value < 0.25f)
					{
						bodyType = BodyPartType.LeftHand;
					}
					else if (value < 0.5f)
					{
						bodyType = BodyPartType.RightFoot;
					}
					else if (value < 0.75f)
					{
						bodyType = BodyPartType.RightHand;
					}
					currentBoss.SeverBossLimb(bodyType);
				}
				else
				{
					currentBoss.SeverBossLimb(iCollision.gameObject);
				}
			}
		}
		if (destroyOnCollision)
		{
			DestroyWeapon();
		}
	}

	public override void DestroyWeapon()
	{
		if (trailPSGO != null)
		{
			trailPSGO.transform.parent = null;
		}
		base.DestroyWeapon();
	}
}
