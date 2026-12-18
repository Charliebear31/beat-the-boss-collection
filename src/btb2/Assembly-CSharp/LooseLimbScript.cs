using System.Collections;
using UnityEngine;

public class LooseLimbScript : MonoBehaviour
{
	private void Start()
	{
	}

	private void Update()
	{
	}

	public IEnumerator DoMoveLimbsToBoss(GameObject iLimb, GameObject iBossLimb, float iWaitTime)
	{
		yield return new WaitForSeconds(iWaitTime - 0.4f);
		GHTool.MoveTo(iLimb, iBossLimb.transform.position, 0.3f);
		yield return new WaitForSeconds(0.3f);
	}
}
