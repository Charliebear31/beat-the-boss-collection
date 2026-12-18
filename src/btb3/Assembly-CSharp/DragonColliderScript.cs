using UnityEngine;

public class DragonColliderScript : MonoBehaviour
{
	public DragonWeaponScript dragonWeaponScript;

	protected virtual void OnTriggerEnter(Collider collider)
	{
		if (!(dragonWeaponScript == null) && collider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			dragonWeaponScript.DoBit(collider);
		}
	}

	protected virtual void OnTriggerStay(Collider collider)
	{
		if (!(dragonWeaponScript == null) && collider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			dragonWeaponScript.DoBit(collider);
		}
	}
}
