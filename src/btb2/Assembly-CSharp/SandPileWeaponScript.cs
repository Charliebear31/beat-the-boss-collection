using UnityEngine;

public class SandPileWeaponScript : WeaponScript
{
	public bool cameFromSwipe;

	protected override void OnCollisionEnter(Collision iCollision)
	{
	}

	private void OnTriggerEnter(Collider iCollider)
	{
		if (!hasCollided && iCollider.gameObject.name == "head")
		{
			hasCollided = true;
			BodyPart component = iCollider.GetComponent<BodyPart>();
			if (component != null)
			{
				component.bossScript.PlaySandInEyesAction();
			}
			if (cameFromSwipe && GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective20).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective20);
			}
		}
	}
}
