using UnityEngine;

public class PianoPassthroughDamageScript : PassThroughWeaponScript
{
	private PianoWeaponScript pianoScript;

	protected override void Start()
	{
		StartCoroutine("AutoDestoryGameObject");
		GHTool.PlaySound(creationSounds, base.transform.position);
		pianoScript = GetComponentInParent<PianoWeaponScript>();
	}

	public void SetWeaponLevel(int level)
	{
		base.weaponLevelInInt = level;
	}

	public override void OnTriggerEnter(Collider iCollider)
	{
		if (pianoScript != null && !pianoScript.hasHitFloor && iCollider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			SendBossDamage(iCollider);
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
		}
	}

	public override void OnTriggerStay(Collider iCollider)
	{
	}
}
