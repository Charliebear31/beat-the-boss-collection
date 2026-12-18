using UnityEngine;

public class SnakeColliderScript : MonoBehaviour
{
	public SnakeWeaponScript snakeWeaponScript;

	protected virtual void OnTriggerEnter(Collider collider)
	{
		if (snakeWeaponScript == null)
		{
			return;
		}
		if (collider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			snakeWeaponScript.DoAttack(collider, instant: false);
		}
		if (collider.gameObject.GetComponent<FoodWeaponScript>() != null)
		{
			DraggableObject component = collider.gameObject.GetComponent<DraggableObject>();
			if (component != null && component.isBeingDragged)
			{
				ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia10, 1);
				snakeWeaponScript.StartCoroutine(snakeWeaponScript.DestroyFoodSoon(collider.gameObject));
				snakeWeaponScript.DoAttack(collider, instant: true);
			}
		}
	}
}
