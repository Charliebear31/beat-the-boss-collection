using UnityEngine;

public class NerfGunWeaponScript : ArrowWeaponScript
{
	public float chanceToBounceOff;

	public float minVelocityToRemoveDarts = 50f;

	protected bool alreadyCollide;

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (!alreadyCollide)
		{
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && Random.Range(0f, 0.999f) >= chanceToBounceOff)
			{
				willAttachToBoss = false;
				willAttachToWall = false;
			}
			else
			{
				Object.Destroy(base.gameObject.collider);
				base.gameObject.AddComponent<destroyThisTimed>().destroyTime = 10f;
				willAttachToBoss = true;
				willAttachToWall = true;
			}
			base.OnCollisionEnter(iCollision);
			alreadyCollide = true;
		}
	}

	protected override void Update()
	{
		base.Update();
		if (hasAttached && boss != null && boss.head.rigidbody.velocity.sqrMagnitude > minVelocityToRemoveDarts)
		{
			theTransform.parent = null;
			base.gameObject.AddComponent<Rigidbody>();
			Object.Destroy(base.gameObject.collider);
			base.gameObject.rigidbody.AddForce(Random.Range(-200f, 200f), Random.Range(-200f, 200f), 0f);
			base.gameObject.AddComponent<destroyThisTimed>().destroyTime = 2f;
		}
	}
}
