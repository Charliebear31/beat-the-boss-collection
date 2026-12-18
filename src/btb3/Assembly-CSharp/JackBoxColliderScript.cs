using UnityEngine;

public class JackBoxColliderScript : MonoBehaviour
{
	public JackBoxWeaponScript jackBoxWeaponScript;

	protected virtual void OnTriggerEnter(Collider collider)
	{
		if (!(jackBoxWeaponScript == null) && collider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			jackBoxWeaponScript.DoAttack(collider);
		}
	}
}
