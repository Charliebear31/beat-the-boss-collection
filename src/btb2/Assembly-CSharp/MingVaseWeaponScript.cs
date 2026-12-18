using UnityEngine;

public class MingVaseWeaponScript : ShardMakerWeaponScript
{
	public bool firstCollision = true;

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		if (!firstCollision)
		{
			return;
		}
		firstCollision = false;
		if ((bool)iCollision.gameObject.GetComponent<WeaponScript>() && iCollision.gameObject.GetComponent<WeaponScript>().weaponID == weaponID && iCollision.gameObject.GetComponent<MingVaseWeaponScript>().firstCollision)
		{
			MingVaseWeaponScript component = iCollision.gameObject.GetComponent<MingVaseWeaponScript>();
			component.DoExplosion(explosionPS[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.transform.position);
			DoExplosion(explosionPS[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.transform.position);
			component.SetIsExploded(e: true);
			SetIsExploded(e: true);
			component.DestroyWeapon();
			DestroyWeapon();
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective62).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective62);
			}
		}
	}
}
