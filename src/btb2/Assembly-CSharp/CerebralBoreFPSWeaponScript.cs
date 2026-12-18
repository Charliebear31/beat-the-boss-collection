using UnityEngine;

public class CerebralBoreFPSWeaponScript : FPSWeaponScript
{
	public GameObject sideCerebralBore;

	public float sidewaysArrivalSpeedMultiplier = 60f;

	protected override void Start()
	{
		base.Start();
	}

	protected override void AttackObject(GameObject iAttachToObject)
	{
		if (sideCerebralBore == null)
		{
			DestroyWeapon();
			return;
		}
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(sideCerebralBore, theTransform.position);
		gameObject.GetComponent<WeaponScript>().InitWeaponScript(theTransform.position, base.weaponLevelInInt);
		Transform transform = PlayScene.instance.mainCamera.transform;
		Vector3 vector = (targetPosition - startingPos) * sidewaysArrivalSpeedMultiplier;
		if (iAttachToObject == null || iAttachToObject.tag != GHConst.TAG_BODY_PART)
		{
			gameObject.rigidbody.AddForce(vector, ForceMode.Acceleration);
		}
		Quaternion rotation = Quaternion.LookRotation(vector, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		gameObject.transform.rotation = rotation;
		DestroyWeapon();
	}
}
