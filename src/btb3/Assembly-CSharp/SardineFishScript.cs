using System.Collections;
using UnityEngine;

public class SardineFishScript : MonoBehaviour
{
	public float waitTime = 0.5f;

	protected StageID currentStage;

	private void Start()
	{
	}

	protected void OnCollisionEnter(Collision iCollision)
	{
	}

	private IEnumerator DisableCollider()
	{
		yield return new WaitForSeconds(waitTime);
		base.gameObject.GetComponent<Collider>().enabled = false;
	}
}
