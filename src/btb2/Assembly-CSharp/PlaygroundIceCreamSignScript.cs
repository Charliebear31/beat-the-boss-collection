using System.Collections;
using UnityEngine;

public class PlaygroundIceCreamSignScript : MonoBehaviour
{
	public AudioClip creationSound;

	public int SCALE_REPEAT = 3;

	private static float SCALE_BIG_DURATION = 0.3f;

	private static float SCALE_SMALL_DURATION = 0.3f;

	private static Vector3 SCALE_BIG = new Vector3(1.1f, 1.1f, 1f);

	private static Vector3 SCALE_SMALL = new Vector3(0.9f, 0.9f, 1f);

	private void Start()
	{
	}

	public void Animate()
	{
		StartCoroutine(DoScaleBigAndSmall(SCALE_REPEAT));
		GHTool.PlaySound(creationSound, base.gameObject.transform.position);
	}

	protected IEnumerator DoScaleBigAndSmall(float iRepeat)
	{
		for (int i = 0; (float)i < iRepeat; i++)
		{
			GHTool.ScaleTo(base.gameObject, SCALE_BIG, SCALE_BIG_DURATION);
			yield return new WaitForSeconds(SCALE_BIG_DURATION);
			GHTool.ScaleTo(base.gameObject, SCALE_SMALL, SCALE_SMALL_DURATION);
			yield return new WaitForSeconds(SCALE_SMALL_DURATION);
		}
	}
}
