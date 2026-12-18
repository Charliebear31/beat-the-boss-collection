using System.Collections;
using UnityEngine;

public class PlaygroundPoopMachineScript : MonoBehaviour
{
	public GameObject poopMaker;

	public PlaygroundPoopMakerScript poopMakerScript;

	public Transform positionLeft;

	public Transform positionRight;

	public GameObject propeller;

	protected bool isAtLeft;

	public float cooldown = 60f;

	public float cooldownVariance = 15f;

	public float flytime = 5f;

	protected virtual void Start()
	{
		base.transform.position = new Vector3(0f, 0f, -0.5f);
		if (poopMaker != null)
		{
			poopMaker.transform.position = positionRight.position;
		}
		StartCoroutine(runPoopMachine());
	}

	private IEnumerator runPoopMachine()
	{
		while (base.gameObject.active)
		{
			yield return new WaitForSeconds(cooldown + Random.Range(0f - cooldownVariance, cooldownVariance));
			poopMakerScript.DoFlyAction(flytime);
			StartCoroutine("rotatePropeller");
			yield return new WaitForSeconds(flytime);
			StopCoroutine("rotatePropeller");
			yield return null;
		}
	}

	private IEnumerator rotatePropeller()
	{
		GameObject image1 = null;
		GameObject image2 = null;
		if (propeller != null)
		{
			image1 = propeller.transform.Find("image1").gameObject;
			image2 = propeller.transform.Find("image2").gameObject;
		}
		if (image1 == null || image2 == null)
		{
			yield break;
		}
		while (true)
		{
			image1.transform.localPosition = Vector3.zero;
			image2.transform.position = GHConst.POS_OFF_SCREEN;
			yield return new WaitForSeconds(0.05f);
			image1.transform.position = GHConst.POS_OFF_SCREEN;
			image2.transform.localPosition = Vector3.zero;
			yield return new WaitForSeconds(0.05f);
		}
	}
}
