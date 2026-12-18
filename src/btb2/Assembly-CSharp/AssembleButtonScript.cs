using System.Collections;
using UnityEngine;

public class AssembleButtonScript : MonoBehaviour
{
	public ParticleSystem starTrail;

	public Transform topLeft;

	public Transform topRight;

	public Transform bottomLeft;

	public Transform bottomRight;

	private float delay;

	public void startAnimation(float idelay)
	{
		delay = idelay;
		StopCoroutine("startTrail");
		StartCoroutine("startTrail");
	}

	private IEnumerator startTrail()
	{
		if (starTrail == null || topLeft == null || topRight == null || bottomRight == null || bottomLeft == null)
		{
			yield break;
		}
		starTrail.enableEmission = false;
		yield return new WaitForSeconds(delay);
		starTrail.transform.localPosition = topLeft.localPosition;
		starTrail.enableEmission = true;
		Transform trailT = starTrail.transform;
		for (int i = 0; i < 2; i++)
		{
			GHTool.MoveTo(starTrail.gameObject, topRight.localPosition, 0.9f);
			while (trailT.localPosition != topRight.localPosition)
			{
				yield return new WaitForSeconds(0.1f);
			}
			GHTool.MoveTo(starTrail.gameObject, bottomRight.localPosition, 0.3f);
			while (trailT.localPosition != bottomRight.localPosition)
			{
				yield return new WaitForSeconds(0.1f);
			}
			GHTool.MoveTo(starTrail.gameObject, bottomLeft.localPosition, 0.9f);
			while (trailT.localPosition != bottomLeft.localPosition)
			{
				yield return new WaitForSeconds(0.1f);
			}
			GHTool.MoveTo(starTrail.gameObject, topLeft.localPosition, 0.3f);
			while (trailT.localPosition != topLeft.localPosition)
			{
				yield return new WaitForSeconds(0.1f);
			}
		}
		starTrail.enableEmission = false;
		yield return null;
	}
}
