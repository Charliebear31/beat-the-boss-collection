using UnityEngine;

public class RussianDollWeaponScript : MeleeWeaponScript
{
	public float hitCountToExplode = 5f;

	public GameObject[] allSubWeaponsToCreate;

	protected override void OnCollisionEnter(Collision collision)
	{
		if ((explosionCount < maximumExplosionTimes || maximumExplosionTimes == -1) && explosionCoolDownTimer <= 0f && (dragger.isBeingDragged || !onlyExplodeOnDragged))
		{
			float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
			if (sqrMagnitude >= velocityToExplode && collision.gameObject.tag == "BodyPart")
			{
				if (dragger.isBeingDragged)
				{
					SendBossDamage(collision);
				}
				else
				{
					BodyPart component = collision.gameObject.GetComponent<BodyPart>();
					new MessageAttackBoss(component, damage[currentLevel], weaponType, woundType, coinsPerHit[currentLevel] * 0.4f, criticalMultiplier);
				}
				GHUtility.PlaySound(collideBossSounds, base.transform.position);
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
				explosionCoolDownTimer = explosionCoolDown;
				explosionCount++;
			}
		}
		if ((float)explosionCount >= hitCountToExplode)
		{
			DollPrefabCreateScript component2 = base.gameObject.GetComponent<DollPrefabCreateScript>();
			component2.parentTransform = base.transform.parent;
			component2.CreateSubWeapons();
			DestroyWeapon();
		}
	}
}
