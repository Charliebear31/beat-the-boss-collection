using System.Collections;
using UnityEngine;

public class GlowScript : MonoBehaviour
{
	public float maxOpacity = 1f;

	public float minOpacity;

	public float duration = 0.5f;

	public bool startFromMax = true;

	private void Start()
	{
		if (!startFromMax)
		{
			float num = minOpacity;
			minOpacity = maxOpacity;
			maxOpacity = num;
		}
		StartCoroutine(StartGLowing());
	}

	private void Update()
	{
	}

	private IEnumerator StartGLowing()
	{
		yield return new WaitForSeconds(0.001f);
		GameController.instance.ghTool.FadeTo(base.gameObject, maxOpacity, 0.0001f);
		yield return new WaitForSeconds(0.01f);
		bool glowToMin = true;
		while (true)
		{
			if (glowToMin)
			{
				GameController.instance.ghTool.FadeTo(base.gameObject, minOpacity, duration);
			}
			else
			{
				GameController.instance.ghTool.FadeTo(base.gameObject, maxOpacity, duration);
			}
			glowToMin = !glowToMin;
			yield return new WaitForSeconds(duration + 0.0001f);
		}
	}
}
