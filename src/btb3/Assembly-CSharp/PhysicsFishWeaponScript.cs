using UnityEngine;

public class PhysicsFishWeaponScript : MeleeWeaponScript
{
	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject == PlayScene.instance.GetBoss().head.gameObject)
		{
			Debug.Log("Sounds Fishy!");
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia31, 1);
			if (Random.value > 0.2f)
			{
				PlayScene.instance.GetBoss().PlayChewingAction(4);
			}
			else
			{
				PlayScene.instance.GetBoss().PlayPukingAction();
			}
			Object.Destroy(base.gameObject);
		}
	}
}
