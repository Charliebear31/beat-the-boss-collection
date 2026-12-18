using UnityEngine;

public class PopcornGrenadePoppedScript : MonoBehaviour
{
	public PopcornGrenadePoppedManager poppedManager;

	protected virtual void OnDestroy()
	{
		if (poppedManager != null)
		{
			poppedManager.DestroyPopcorn();
		}
	}
}
