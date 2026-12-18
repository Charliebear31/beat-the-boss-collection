using UnityEngine;

public class ClawWeaponScript : SlashWeaponScript
{
	public GameObject ripEffect;

	public float[] ripTimeByLevel;

	public float[] hitCoolDownTimeByLevel;

	public float severLimbChance;

	protected float coolDownTimer;

	protected bool hasCollidedBoss;

	protected override void Start()
	{
		base.Start();
		PrefabGenerator2 component = ripEffect.GetComponent<PrefabGenerator2>();
		component.overThisTime = ripTimeByLevel[base.weaponLevelInInt];
		coolDownTimer = hitCoolDownTimeByLevel[base.weaponLevelInInt];
	}

	protected override void Update()
	{
		if (coolDownTimer >= 0f)
		{
			coolDownTimer -= Time.deltaTime;
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (!(coolDownTimer <= 0f))
		{
			return;
		}
		coolDownTimer = hitCoolDownTimeByLevel[base.weaponLevelInInt];
		if (!(collision.gameObject.tag == GHConst.TAG_BODY_PART))
		{
			return;
		}
		SendBossDamage(collision);
		hasCollidedBoss = true;
		GHTool.PlaySound(collideBossSounds, base.transform.position);
		DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, collision.transform.position);
		if (GameModel.IsRatedR() && Random.value < severLimbChance)
		{
			float value = Random.value;
			BodyPartType bodyPartType = BodyPartType.LeftFoot;
			if (value < 0.25f)
			{
				bodyPartType = BodyPartType.LeftHand;
			}
			else if (value < 0.5f)
			{
				bodyPartType = BodyPartType.RightFoot;
			}
			else if (value < 0.75f)
			{
				bodyPartType = BodyPartType.RightHand;
			}
			BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
			if (currentBoss != null && currentBoss.IsLimbSevered(bodyPartType))
			{
				BS.SeverBossLimb(collision.gameObject);
			}
			else
			{
				BS.SeverBossLimb(bodyPartType);
			}
		}
	}
}
