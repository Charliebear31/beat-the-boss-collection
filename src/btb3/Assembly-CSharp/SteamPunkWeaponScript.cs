using UnityEngine;

public class SteamPunkWeaponScript : GrenadeWeaponScript
{
	public GameObject laser;

	public Transform laserEmitter;

	public float laserSpeed;

	public ParticleSystem trail;

	public float shotCoolDown;

	private float currentCoolDown;

	private bool canShoot;

	private BossScript boss;

	protected override void Start()
	{
		SoundManager.instance.PlaySound(creationSounds, base.transform.position);
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (boss.IsBossDead())
		{
			DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.transform.position);
		}
		else if (iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			trail.Stop();
			canShoot = true;
			base.gameObject.transform.parent = iCollision.transform;
			Object.Destroy(base.gameObject.GetComponent<Rigidbody>());
		}
		else
		{
			DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.transform.position);
		}
	}

	protected override void Update()
	{
		base.Update();
		if (!canShoot)
		{
			return;
		}
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		Quaternion b = Quaternion.LookRotation(boss.body.transform.position - base.gameObject.transform.position, new Vector3(0f, 0f, -1f));
		b.x = 0f;
		b.y = 0f;
		base.gameObject.transform.rotation = Quaternion.Slerp(base.gameObject.transform.rotation, b, Time.deltaTime * 8f);
		if (currentCoolDown >= 0f)
		{
			currentCoolDown -= Time.deltaTime;
			return;
		}
		currentCoolDown = shotCoolDown;
		if (!boss.IsBossDead())
		{
			GameObject gameObject = Object.Instantiate(laser);
			WeaponScript component = gameObject.GetComponent<WeaponScript>();
			component.InitWeaponScript(laserEmitter.position, base.weaponLevelInInt);
			gameObject.transform.rotation = base.transform.rotation;
			gameObject.GetComponent<Rigidbody>().velocity = base.transform.up.normalized * laserSpeed;
		}
	}
}
