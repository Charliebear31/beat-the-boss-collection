using UnityEngine;

public class PlaygroundPoopMakerWeaponInterceptorScript : MonoBehaviour
{
	public PlaygroundPoopMakerScript parentScript;

	protected virtual void OnTriggerEnter(Collider iCollider)
	{
		bool flag = false;
		if (iCollider.gameObject.GetComponent<GunWeaponScript>() != null)
		{
			Debug.Log("Hamster shot with a gun!!");
			flag = true;
		}
		if (flag && parentScript != null)
		{
			parentScript.DoAttackedAction();
		}
	}
}
