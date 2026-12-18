using UnityEngine;

public class GrappleChainsawSawScript : PassThroughWeaponScript
{
	public GameObject mainWeapon;

	public GameObject secondaryExplosion;

	public bool isSawOn;

	public GameObject[] randomStreak;

	public int steakDropChance = 5;

	public GameObject eyeballs;

	private bool isRatedR;

	private GrappleChainsawWeaponScript iWeaponBody;

	protected override void Start()
	{
		StartCoroutine("AutoDestoryGameObject");
		GHTool.PlaySound(creationSounds, base.transform.position);
		iWeaponBody = mainWeapon.GetComponent<GrappleChainsawWeaponScript>();
		if (GameModel.IsRatedR())
		{
			isRatedR = true;
		}
	}

	public void SetSawLevel(int level)
	{
		base.weaponLevelInInt = level;
	}

	public override void OnTriggerEnter(Collider iCollider)
	{
		if (isSawOn && iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollidedBoss && isSawOn)
		{
			base.OnTriggerEnter(iCollider);
			iWeaponBody.hitCount++;
			int num = (int)(Random.value * 100f);
			if (iWeaponBody.hitCount >= 9)
			{
				iWeaponBody.AddBlood();
				iWeaponBody.hitCount = 0;
			}
			else if (iWeaponBody.hitCount >= 6 && num < 30)
			{
				iWeaponBody.AddBlood();
			}
			else if (iWeaponBody.hitCount >= 3 && num < 10)
			{
				iWeaponBody.AddBlood();
			}
			if (PlayScene.instance.GetBoss().IsBossDead() && (int)(Random.value * 100f) < steakDropChance)
			{
				GameObject gameObject = Object.Instantiate(eyeballs) as GameObject;
				gameObject.transform.position = iCollider.gameObject.transform.position;
			}
		}
	}

	public override void OnTriggerStay(Collider iCollider)
	{
		if (!(iCollider.gameObject.tag == GHConst.TAG_BODY_PART) || hasCollidedBoss || !isSawOn)
		{
			return;
		}
		base.OnTriggerStay(iCollider);
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			DoExplosion(secondaryExplosion, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
		}
		if ((int)(Random.value * 100f) < steakDropChance)
		{
			GameObject gameObject = Object.Instantiate(randomStreak[Random.Range(0, randomStreak.Length)]) as GameObject;
			gameObject.transform.position = iCollider.gameObject.transform.position;
		}
		if (isRatedR && Random.value < 0.1f)
		{
			if (PlayScene.instance.GetBoss().IsBossDead())
			{
				PlayScene.instance.GetBoss().SeverBossLimb(iCollider.gameObject, doEvenIfDead: true);
			}
			else if (!iCollider.gameObject.name.Contains("head"))
			{
				PlayScene.instance.GetBoss().SeverBossLimb(iCollider.gameObject, doEvenIfDead: true);
			}
		}
		if (PlayScene.instance.GetBoss().IsBossDead() && (int)(Random.value * 100f) < steakDropChance)
		{
			GameObject gameObject2 = Object.Instantiate(eyeballs) as GameObject;
			gameObject2.transform.position = iCollider.gameObject.transform.position;
		}
	}
}
