using System.Collections;
using UnityEngine;

public class TennisBallScript : MonoBehaviour
{
	public AudioClip tennisBallHitSound;

	public GameObject objectivePS;

	protected bool lastHitRacketTrue;

	public float minDistanceForObjective = 1.5f;

	private float ballLocation;

	public bool objectiveIsEnabled = true;

	private void Update()
	{
	}

	protected void OnCollisionEnter(Collision iCollision)
	{
		float x = PlayScene.instance.GetBoss().head.transform.position.x;
		Debug.Log("Last Hit Racket= " + lastHitRacketTrue + "  Diff :" + Mathf.Abs(x - ballLocation));
		if (iCollision.gameObject.tag == "Racket")
		{
			ballLocation = base.gameObject.transform.position.x;
			lastHitRacketTrue = true;
			if (tennisBallHitSound != null)
			{
				SoundManager.instance.PlaySound(tennisBallHitSound, base.transform.position);
				float sqrMagnitude = iCollision.rigidbody.velocity.sqrMagnitude;
				if (sqrMagnitude > 150f)
				{
					Debug.Log(" Hit hard enough?? ");
					GetComponent<Rigidbody>().AddForce((base.transform.position - iCollision.rigidbody.transform.position) * 1000f, ForceMode.Force);
					base.transform.GetComponent<TrailRenderer>().enabled = true;
					StartCoroutine(stopPs());
				}
			}
		}
		else if (iCollision.gameObject.tag == "BodyPart" && lastHitRacketTrue && Mathf.Abs(x - ballLocation) > minDistanceForObjective && objectiveIsEnabled)
		{
			if (objectivePS != null)
			{
				objectivePS.SetActive(value: true);
			}
			Debug.Log("Objective Unlocked");
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia32, 1);
			lastHitRacketTrue = false;
		}
		else
		{
			lastHitRacketTrue = false;
		}
	}

	private IEnumerator stopPs()
	{
		yield return new WaitForSeconds(0.3f);
		base.transform.GetComponent<TrailRenderer>().enabled = false;
	}
}
