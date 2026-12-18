using UnityEngine;

public class GHTriggerFlagScript : MonoBehaviour
{
	public bool HasBeenTriggered;

	public void OnTriggerEnter(Collider icollide)
	{
		HasBeenTriggered = true;
	}
}
