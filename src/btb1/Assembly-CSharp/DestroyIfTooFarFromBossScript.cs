using System.Collections;
using UnityEngine;

public class DestroyIfTooFarFromBossScript : MonoBehaviour
{
	public delegate void DestroyIfTooFarHandler(string message);

	protected GameObject stabbedBodyPart;

	public DestroyIfTooFarHandler handler;

	public float overlapRadius = 0.001f;

	private void Start()
	{
	}

	private void Update()
	{
	}

	private IEnumerator DestroyIfTooFarFromBoss()
	{
		yield return new WaitForSeconds(0.1f);
		Collider[] colliders = Physics.OverlapSphere(base.transform.position, overlapRadius);
		bool needToDestroy = true;
		Collider[] array = colliders;
		foreach (Collider oneCollider in array)
		{
			if ((bool)oneCollider && oneCollider.gameObject == stabbedBodyPart)
			{
				needToDestroy = false;
			}
		}
		if (needToDestroy && handler != null)
		{
			handler("called in DITF");
		}
	}

	public void CheckIfTooFar(GameObject iStabbedBodyPart)
	{
		stabbedBodyPart = iStabbedBodyPart;
		StartCoroutine(DestroyIfTooFarFromBoss());
	}
}
