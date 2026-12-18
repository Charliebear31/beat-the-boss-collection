using UnityEngine;

public class NailGunWeaponScript : ArrowWeaponScript
{
	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		BodyPart component = iCollision.gameObject.GetComponent<BodyPart>();
		if (component != null && (component.bodyPartType == BodyPartType.LeftFoot || component.bodyPartType == BodyPartType.RightFoot))
		{
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia9, 1);
		}
	}
}
