using UnityEngine;

public class CupidArrowWeaponScript : WeaponScript
{
	protected void OnTriggerEnter(Collider iCollider)
	{
		if (!(base.transform.parent == null) || (!(iCollider.gameObject.tag == GHConst.TAG_BODY_PART) && !(iCollider.gameObject.tag == GHConst.TAG_WALL)))
		{
			return;
		}
		Object.Destroy(base.rigidbody);
		Object.Destroy(base.collider);
		base.transform.parent = iCollider.gameObject.transform;
		Vector3 localPosition = base.transform.localPosition;
		localPosition.z = 0.03f;
		base.transform.localPosition = localPosition;
		if (Random.value < 0.04f)
		{
			if (Random.value < 0.2f)
			{
				PlayScene.instance.GetCurrentBoss().PlayDance1Action();
			}
			PlayScene.instance.GetCurrentBoss().PlayDazzledAction();
		}
		SendBossDamage(iCollider, iCanSetExpression: false);
		float num = explosionTorque;
		if (PlayScene.instance.GetBossBodyTransform().position.x > base.transform.position.x)
		{
			num *= -1f;
		}
		GHTool.PlaySound(collideBossSounds[0]);
		DoExplosion(explosionPSOnBossPrefab[0], explosionForce, num, explosionRadius, explosionUpwardMult, base.transform.position);
	}
}
