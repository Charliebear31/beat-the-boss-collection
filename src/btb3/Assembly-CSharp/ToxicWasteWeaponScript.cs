using UnityEngine;

public class ToxicWasteWeaponScript : WeaponScript
{
	public float velocityToExplode = 20f;

	public AudioClip[] breakSound;

	public GameObject glowingPS;

	public Color glowColor = Color.green;

	public float glowIncrement = 0.1f;

	protected BossScript boss;

	protected bool exploded;

	protected static ParticleSystem headPS;

	protected static ParticleSystem bodyPS;

	protected override void OnCollisionEnter(Collision collision)
	{
		if (!exploded)
		{
			float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
			if (collision.gameObject.tag == "BodyPart" && sqrMagnitude >= velocityToExplode / 3f)
			{
				SendBossDamage(collision);
				SoundManager.instance.PlaySound(collideBossSounds, base.transform.position);
			}
			if (sqrMagnitude >= velocityToExplode)
			{
				exploded = true;
				GameObject explosionPrefabOnBoss = GetExplosionPrefabOnBoss();
				if (explosionPrefabOnBoss != null)
				{
					DoExplosion(explosionPrefabOnBoss, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
				}
				if (collision.gameObject.tag == "BodyPart")
				{
					boss = PlayScene.instance.GetBoss();
					if (boss != null)
					{
						boss.changeEntireBossColour(glowColor, glowIncrement, dontHealColourUntilNextDeath: false);
						if (base.weaponLevelInInt > 0)
						{
							if (!bodyPS && glowingPS != null)
							{
								GameObject gameObject = Object.Instantiate(glowingPS);
								bodyPS = gameObject.GetComponent<ParticleSystem>();
								if (bodyPS != null)
								{
									bodyPS.transform.parent = boss.bodyTransform;
									bodyPS.transform.localPosition = Vector3.forward * 0.1f;
								}
							}
							if (!headPS && glowingPS != null)
							{
								GameObject gameObject2 = Object.Instantiate(glowingPS);
								headPS = gameObject2.GetComponent<ParticleSystem>();
								if (headPS != null)
								{
									headPS.transform.parent = boss.headTransform;
									headPS.transform.localPosition = Vector3.forward * 0.1f;
								}
							}
						}
					}
				}
				SoundManager.instance.PlaySound(breakSound, base.transform.position);
				DestroyWeapon();
			}
		}
		if (collision.gameObject.tag == GHConst.TAG_WALL)
		{
			SoundManager.instance.PlaySound(collideWallSounds, base.transform.position);
		}
	}
}
