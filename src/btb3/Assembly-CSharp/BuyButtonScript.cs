using System.Collections;
using UnityEngine;

public class BuyButtonScript : MonoBehaviour
{
	public ParticleSystem starTrail;

	public Transform topLeft;

	public Transform topRight;

	public Transform bottomLeft;

	public Transform bottomRight;

	private float incScale = 1.05f;

	public void startAnimation()
	{
		StartCoroutine(startTrail());
		StartCoroutine(startAction());
	}

	private IEnumerator startAction()
	{
		yield return new WaitForSeconds(1f);
		while (base.gameObject.activeInHierarchy)
		{
			GHTool.ScaleTo(base.gameObject, new Vector3(incScale, incScale, 1f), 0.3f);
			yield return new WaitForSeconds(0.3f);
			GHTool.StopAnimation(base.gameObject);
			GHTool.ScaleTo(base.gameObject, new Vector3(1f, 1f, 1f), 0.3f);
			yield return new WaitForSeconds(0.3f);
		}
	}

	private IEnumerator startTrail()
	{
		if (GetComponent<Collider>() == null || starTrail == null || topLeft == null || topRight == null || bottomRight == null || bottomLeft == null)
		{
			yield break;
		}
		starTrail.transform.localPosition = topLeft.localPosition;
		starTrail.enableEmission = true;
		Transform trailT = starTrail.transform;
		while (base.gameObject.activeInHierarchy)
		{
			while (trailT.localPosition != topLeft.localPosition)
			{
				yield return new WaitForSeconds(0.1f);
			}
			GHTool.MoveTo(starTrail.gameObject, topRight.localPosition, 0.7f);
			yield return new WaitForSeconds(0.7f);
			while (trailT.localPosition != topRight.localPosition)
			{
				yield return new WaitForSeconds(0.1f);
			}
			GHTool.MoveTo(starTrail.gameObject, bottomRight.localPosition, 0.7f);
			yield return new WaitForSeconds(0.7f);
			while (trailT.localPosition != bottomRight.localPosition)
			{
				yield return new WaitForSeconds(0.1f);
			}
			GHTool.MoveTo(starTrail.gameObject, bottomLeft.localPosition, 0.7f);
			yield return new WaitForSeconds(0.7f);
			while (trailT.localPosition != bottomLeft.localPosition)
			{
				yield return new WaitForSeconds(0.1f);
			}
			GHTool.MoveTo(starTrail.gameObject, topLeft.localPosition, 0.7f);
			yield return new WaitForSeconds(0.7f);
		}
		yield return null;
	}
}
