using UnityEngine;

public class SlingshotTurdWeaponScript : FoodWeaponScript
{
	protected override void OnCollisionEnter(Collision collision)
	{
		if (collision.gameObject.tag == GHConst.TAG_BODY_PART && collision.relativeVelocity.sqrMagnitude >= velocityToExplode)
		{
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia21, 1);
		}
		base.OnCollisionEnter(collision);
	}
}
