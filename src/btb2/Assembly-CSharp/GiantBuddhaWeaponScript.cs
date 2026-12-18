using System.Collections;
using UnityEngine;

public class GiantBuddhaWeaponScript : WeaponScript
{
	private double updateTime = 0.2;

	private double timestamp;

	public GameObject FloorImpactPS;

	public float hitBossVelocitySquare;

	private bool flamingFlag = true;

	public GameObject[] fire;

	private bool hasHitFloor;

	public GameObject DamageBox;

	protected override void Start()
	{
		StartCoroutine("AutoDestoryGameObject");
		GHTool.PlaySound(creationSounds, base.transform.position);
		if (Random.Range(1, 10) > 3)
		{
			Color color = base.gameObject.GetComponent<tk2dSprite>().color;
			color.g = 1f;
			color.b = 1f;
			GHTool.SetNewColor(base.gameObject.GetComponent<tk2dSprite>(), color);
			for (int i = 0; i < fire.Length; i++)
			{
				Object.Destroy(fire[i]);
			}
			flamingFlag = false;
		}
		DamageBox.GetComponent<GiantBuddhaPassthroughDamageScript>().SetWeaponLevel(base.weaponLevelInInt);
		PlayScene.instance.GetBoss().SetBossExpression(BossExpression.Sad);
	}

	protected override void Update()
	{
		if (flamingFlag && (double)Time.fixedTime - timestamp > updateTime)
		{
			timestamp = Time.time;
			Color color = base.gameObject.GetComponent<tk2dSprite>().color;
			if (color.g < 1f)
			{
				color.g += 0.1f;
			}
			if (color.b < 1f)
			{
				color.b += 0.1f;
			}
			GHTool.SetNewColor(base.gameObject.GetComponent<tk2dSprite>(), color);
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		float sqrMagnitude = base.gameObject.rigidbody.velocity.sqrMagnitude;
		GameObject iExplosionPrefab = null;
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && sqrMagnitude >= hitBossVelocitySquare)
		{
			iExplosionPrefab = explosionPSOnBossPrefab[base.weaponLevelInInt];
			SendBossDamage(iCollision, coinsPerHit[base.weaponLevelInInt], damage[base.weaponLevelInInt]);
			DoExplosion(iExplosionPrefab, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollision.gameObject.transform.position);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
		}
		else if (iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			GHTool.PlaySound(collideWallSounds[0]);
			SendBossDamage(iCollision, coinsPerHit[base.weaponLevelInInt], damage[base.weaponLevelInInt]);
			BossScript boss = PlayScene.instance.GetBoss();
			DoExplosion(iExplosionPrefab, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, boss.gameObject.transform.position);
			if (iCollision.gameObject.name == "BottomWall" && !hasHitFloor)
			{
				Vector3 position = base.transform.position;
				position.y -= 0.3f;
				DoExplosion(FloorImpactPS, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, position);
				hasHitFloor = true;
			}
		}
	}

	public override void DestroyWeapon()
	{
		StartCoroutine(SelfDestruct());
	}

	private IEnumerator SelfDestruct()
	{
		PlayScene.instance.GetBoss().SetBossExpression(BossExpression.Normal);
		Vector3 exitForce = new Vector3(1 - 2 * Random.Range(0, 2), 2f, 0f);
		if (PlayScene.instance.GetCurrentStageID() == StageID.Spaceship)
		{
			exitForce = new Vector3(0f, -2f, 0f);
		}
		if (base.rigidbody != null)
		{
			base.rigidbody.AddForce(exitForce, ForceMode.VelocityChange);
		}
		GetComponent<Collider>().isTrigger = true;
		yield return new WaitForSeconds(1.5f);
		Object.Destroy(base.gameObject);
	}
}
