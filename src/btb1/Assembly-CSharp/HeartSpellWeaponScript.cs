using UnityEngine;

public class HeartSpellWeaponScript : ArrowWeaponScript
{
	public Color[] colours;

	public int hitPoints = 4;

	public ParticleSystem trailPS;

	protected override void Start()
	{
		base.Start();
		int num = colours.Length;
		num /= 3 - currentLevel;
		GetComponent<tk2dSprite>().color = colours[Random.Range(0, num)];
		trailPS.startColor = GetComponent<tk2dSprite>().color;
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (collision.collider.gameObject.tag == "BodyPart")
		{
			base.rigidbody.AddForce(base.transform.position - collision.gameObject.transform.position * homingForce, ForceMode.Acceleration);
			SendBossDamage(collision);
			GHUtility.PlaySound(collideBossSounds, base.transform.position);
			Vector3 position = base.transform.position;
			position = (base.transform.position + collision.transform.position) / 2f;
			DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position, collision.gameObject);
			hitPoints--;
			if (hitPoints <= 0)
			{
				DestroyWeapon();
			}
		}
	}

	public override void DoExplosion(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition, GameObject collisionGO)
	{
		Vector3 iPosition2 = iPosition;
		if (destroyAnimationInFrontOfBoss)
		{
			iPosition2.z = -0.7f;
		}
		if (prefabExplosion != null)
		{
			GameObject gameObject = GameController.instance.InstantiatePS(prefabExplosion, iPosition2, Quaternion.identity);
			if (collisionGO != null && gameObject != null)
			{
				gameObject.transform.parent = collisionGO.transform;
				ParticleSystem[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystem>();
				ParticleSystem[] array = componentsInChildren;
				foreach (ParticleSystem particleSystem in array)
				{
					particleSystem.startColor = GetComponent<tk2dSprite>().color;
				}
			}
		}
		GHUtility.PlaySound(explosionSounds, iPosition);
		AddForceAndTorque(torqueToOthers, iRadius, iPower, iUpwardMult, iPosition);
		AddWallRemains(iPosition);
	}
}
