using UnityEngine;

public class AirStrikeMissileWeaponScript : GrenadeWeaponScript
{
	public float timeTilEnableCollider = 0.5f;

	private float enableColliderTimer;

	protected override void Start()
	{
		base.Start();
		AudioClip[] array = creationSounds;
		foreach (AudioClip iAudioClip in array)
		{
			GHUtility.PlaySound(iAudioClip, base.transform.position, 0.5f);
		}
		currentLevel = GameController.instance.GetAllWeaponLevels()[(int)weaponType];
		GetComponent<Collider>().enabled = false;
	}

	protected override void Update()
	{
		base.Update();
		enableColliderTimer += Time.deltaTime;
		if (enableColliderTimer > timeTilEnableCollider)
		{
			GetComponent<Collider>().enabled = true;
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (!(collision.collider.gameObject.name == "AirStrike") && !(collision.collider.gameObject.name == "Top Wall"))
		{
			DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
		}
	}
}
