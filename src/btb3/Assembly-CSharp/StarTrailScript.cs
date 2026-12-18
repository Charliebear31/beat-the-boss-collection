using System.Collections;
using UnityEngine;

public class StarTrailScript : MonoBehaviour
{
	public ParticleSystem starTrail;

	public bool autoStart;

	public Transform topLeft;

	public Transform topRight;

	public Transform bottomLeft;

	public Transform bottomRight;

	public float orbitDuration = 2.8f;

	public float waitDuration;

	private float horizontalTime;

	private float verticalTime;

	private bool isTrailOn;

	private void Start()
	{
		if (starTrail != null)
		{
			starTrail.enableEmission = false;
		}
		float num = topRight.localPosition.x - topLeft.localPosition.x;
		float num2 = topRight.localPosition.y - bottomRight.localPosition.y;
		horizontalTime = 0.5f * orbitDuration * num / (num2 + num);
		verticalTime = 0.5f * orbitDuration - horizontalTime;
		if (autoStart)
		{
			StartTrail();
		}
	}

	public void StartTrail()
	{
		StartCoroutine("StartTrailEnum");
		isTrailOn = true;
	}

	public void StopTrail()
	{
		StopCoroutine("StartTrailEnum");
		starTrail.enableEmission = false;
		isTrailOn = false;
	}

	private IEnumerator StartTrailEnum()
	{
		if (starTrail == null || topLeft == null || topRight == null || bottomRight == null || bottomLeft == null)
		{
			yield break;
		}
		starTrail.transform.localPosition = topLeft.localPosition;
		yield return new WaitForSeconds(0.01f);
		starTrail.enableEmission = true;
		Transform trailT = starTrail.transform;
		float EXTRA_WAIT = 0.05f;
		while (base.gameObject.activeInHierarchy)
		{
			GHTool.MoveTo(starTrail.gameObject, topRight.localPosition, horizontalTime, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
			yield return new WaitForSeconds(horizontalTime + EXTRA_WAIT);
			GHTool.MoveTo(starTrail.gameObject, bottomRight.localPosition, verticalTime, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
			yield return new WaitForSeconds(verticalTime + EXTRA_WAIT);
			GHTool.MoveTo(starTrail.gameObject, bottomLeft.localPosition, horizontalTime, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
			yield return new WaitForSeconds(horizontalTime + EXTRA_WAIT);
			GHTool.MoveTo(starTrail.gameObject, topLeft.localPosition, verticalTime, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
			yield return new WaitForSeconds(verticalTime + EXTRA_WAIT);
			if (waitDuration > 0.01f)
			{
				starTrail.enableEmission = false;
				yield return new WaitForSeconds(waitDuration);
				if (isTrailOn)
				{
					starTrail.enableEmission = true;
				}
			}
		}
		yield return null;
	}
}
