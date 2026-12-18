using System.Collections;
using UnityEngine;

public class ArcadeLaserGunBeamScript : MonoBehaviour
{
	public float DestroyTime = 0.5f;

	protected virtual void Start()
	{
		StartCoroutine(startDestroy());
	}

	private IEnumerator startDestroy()
	{
		yield return new WaitForSeconds(DestroyTime);
		Object.Destroy(base.gameObject);
	}
}
