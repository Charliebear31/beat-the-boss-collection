using UnityEngine;

public class DumbbellWeaponScript : WeaponScript
{
	private BossScript boss;

	public float velocityToExplode = 10f;

	protected override void Start()
	{
		base.Start();
		boss = PlayScene.instance.GetBoss();
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (collision.gameObject.tag == "BodyPart" && sqrMagnitude >= velocityToExplode / 3f)
		{
			SendBossDamage(collision, iCanSetExpression: true);
			if (Random.value > 0.5f)
			{
				boss.PlayOuchAction();
			}
		}
		if (sqrMagnitude >= velocityToExplode)
		{
			GHTool.PlaySound(collideBossSounds, base.transform.position, soundVolume / 5f);
		}
		if (collision.gameObject.tag == GHConst.TAG_WALL)
		{
			GHTool.PlaySound(collideWallSounds, base.transform.position, soundVolume);
		}
	}
}
