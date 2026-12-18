using System.Collections;
using UnityEngine;

public class PulsateSpriteScript : MonoBehaviour
{
	public Vector3 SCALE_UP = new Vector3(1.1f, 1.1f, 1.1f);

	public Vector3 SCALE_DOWN = new Vector3(0.93f, 0.93f, 0.93f);

	public Vector3 SCALE_ORIGINAL = new Vector3(1f, 1f, 1f);

	public float DUR_UP = 0.25f;

	public float DUR_DOWN = 0.06f;

	public float DUR_ORIGINAL = 0.01f;

	public float WAIT_NEXT_OSCIL = 0.4f;

	public int OSCIL = 3;

	private void Start()
	{
		StartPulsateHotIcon();
	}

	private void StartPulsateHotIcon()
	{
		StopCoroutine("PulsateHotIconHelper");
		StartCoroutine("PulsateHotIconHelper");
	}

	private void StopPulsateHotIcon()
	{
		StopCoroutine("PulsateHotIconHelper");
	}

	private IEnumerator PulsateHotIconHelper()
	{
		while (true)
		{
			for (int i = 0; i < OSCIL; i++)
			{
				GHTool.ScaleTo(base.gameObject, SCALE_UP, DUR_UP);
				GHTool.ScaleTo(base.gameObject, SCALE_UP, DUR_UP);
				GHTool.ScaleTo(base.gameObject, SCALE_UP, DUR_UP);
				yield return new WaitForSeconds(DUR_UP + 0.005f);
				GHTool.ScaleTo(base.gameObject, SCALE_DOWN, DUR_DOWN);
				GHTool.ScaleTo(base.gameObject, SCALE_DOWN, DUR_DOWN);
				GHTool.ScaleTo(base.gameObject, SCALE_DOWN, DUR_DOWN);
				yield return new WaitForSeconds(DUR_DOWN + 0.005f);
				GHTool.ScaleTo(base.gameObject, SCALE_ORIGINAL, DUR_ORIGINAL);
				GHTool.ScaleTo(base.gameObject, SCALE_ORIGINAL, DUR_ORIGINAL);
				GHTool.ScaleTo(base.gameObject, SCALE_ORIGINAL, DUR_ORIGINAL);
				yield return new WaitForSeconds(DUR_ORIGINAL + 0.005f);
			}
			yield return new WaitForSeconds(WAIT_NEXT_OSCIL);
		}
	}
}
