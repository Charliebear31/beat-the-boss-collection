using System.Collections;
using UnityEngine;

public class StageNewYorkScript : StageScript
{
	public float taxiTimeMin = 30f;

	public float taxiTimeMax = 220f;

	public NewYorkTaxiScript taxiScript;

	public float spidermanTimeMin = 30f;

	public float spidermanTimeMax = 60f;

	public StageObjectLWFScript spiderManLWF;

	protected Vector3 POS_IPAD_PLATFORM = new Vector3(0f, -0.903f, -0.1f);

	protected override void Start()
	{
		base.Start();
		StartCoroutine(SendTaxi());
		StartCoroutine(SendSpiderman());
	}

	protected IEnumerator SendTaxi()
	{
		yield return new WaitForSeconds(Random.Range(taxiTimeMin, taxiTimeMax));
		if (taxiScript != null)
		{
			taxiScript.MoveTaxi();
			StartCoroutine(SendTaxi());
		}
	}

	protected IEnumerator SendSpiderman()
	{
		yield return new WaitForSeconds(Random.Range(spidermanTimeMin, spidermanTimeMax));
		if (spiderManLWF != null)
		{
			spiderManLWF.PlayAnimation();
			StartCoroutine(SendSpiderman());
		}
	}
}
