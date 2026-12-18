using UnityEngine;

public class GunWeaponScript : WeaponScript
{
	public bool destroyOnCollision;

	public bool bloodOnCamera;

	public bool bulletHoles = true;

	public float bulletChance = 0.3f;

	public float[] chanceToSeverLimbsOnHit = new float[2];

	protected Rigidbody thePhysics;

	protected override void Start()
	{
		base.Start();
		thePhysics = base.rigidbody;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		if (!GameModel.instance.serverVars.isInReview && !GameModel.instance.BelowLevelToHaveBlood() && bloodOnCamera && GameModel.IsRatedR() && iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			PlayScene.instance.mainCameraScript.AddScreenBlood();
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
}
