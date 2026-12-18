using UnityEngine;

public class CandyShopCandyWeaponScript : SwordActionMeleeWeaponScript
{
	private CandyShopStageScript callbackStage;

	public ParticleSystem destroyPS;

	public AudioClip[] destroySounds;

	private float hp = 2500f;

	public void Init(Vector3 position, int level, CandyShopStageScript stage)
	{
		InitWeaponScript(position, level);
		callbackStage = stage;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		float sqrMagnitude = base.gameObject.rigidbody.velocity.sqrMagnitude;
		if (!hasCollidedBoss && iCollision.gameObject.tag == GHConst.TAG_BODY_PART && sqrMagnitude >= hitBossVelocitySquare)
		{
			hp -= sqrMagnitude;
		}
		base.OnCollisionEnter(iCollision);
		if (hp < 0f)
		{
			DestroyWeapon();
		}
	}

	public override void DestroyWeapon()
	{
		callbackStage.HandleWeaponCallback();
		destroyPS.gameObject.GetComponent<AutoDestroyObject>().enabled = true;
		destroyPS.transform.parent = null;
		destroyPS.Play();
		GHTool.PlaySound(destroySounds, base.transform.position);
		base.DestroyWeapon();
	}
}
