using System.Collections;
using UnityEngine;

public class WindowLightScript : MonoBehaviour
{
	public bool pattern0 = true;

	public bool pattern1 = true;

	public bool pattern2 = true;

	private tk2dSprite lightSprite;

	private bool[] patterns = new bool[3];

	private void Awake()
	{
		lightSprite = base.gameObject.GetComponent<tk2dSprite>();
		if (lightSprite == null)
		{
			base.gameObject.SetActive(value: false);
		}
		patterns[0] = pattern0;
		patterns[1] = pattern1;
		patterns[2] = pattern2;
	}

	private void Start()
	{
		RunPattern(0);
	}

	private void RunPattern(int iPattern)
	{
		StartCoroutine(RunPatternHelper(iPattern));
	}

	private IEnumerator RunPatternHelper(int iPattern)
	{
		while (true)
		{
			StopCoroutine("RunPattern" + iPattern);
			StartCoroutine("RunPattern" + iPattern);
			yield return new WaitForSeconds(4f);
		}
	}

	private IEnumerator RunPattern0()
	{
		float DUR = 2f;
		float IN = 1f;
		float OUT = 1f;
		GHTool.FadeTo(base.gameObject, IN, DUR);
		yield return new WaitForSeconds(DUR);
		GHTool.FadeTo(base.gameObject, OUT, DUR);
		yield return new WaitForSeconds(DUR);
	}

	private IEnumerator RunPattern1()
	{
		float DUR = 2f;
		float IN = 1f;
		float OUT = 1f;
		GHTool.FadeTo(base.gameObject, IN, DUR);
		yield return new WaitForSeconds(DUR + 0.05f);
		GHTool.FadeTo(base.gameObject, OUT, DUR);
		yield return new WaitForSeconds(DUR + 0.05f);
	}
}
