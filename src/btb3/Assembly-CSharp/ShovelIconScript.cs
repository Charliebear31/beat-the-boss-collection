using System.Collections;
using UnityEngine;

public class ShovelIconScript : MonoBehaviour
{
	public tk2dSprite NewBlood;

	public float waitTime1 = 0.1f;

	public float waitTime2 = 0.5f;

	private void Start()
	{
		if (NewBlood != null && GameModel.IsRatedR())
		{
			StartCoroutine(FadeBlood());
		}
	}

	private void Update()
	{
	}

	private IEnumerator FadeBlood()
	{
		yield return new WaitForSeconds(waitTime2);
		for (float j = 0f; j < 1f; j += 0.1f)
		{
			yield return new WaitForSeconds(waitTime1);
			Color col2 = NewBlood.color;
			col2.a = j;
			NewBlood.color = col2;
		}
		yield return new WaitForSeconds(waitTime2);
		for (float i = 1f; i > 0.1f; i -= 0.1f)
		{
			yield return new WaitForSeconds(waitTime1);
			Color col = NewBlood.color;
			col.a = i;
			NewBlood.color = col;
		}
		StartCoroutine(FadeBlood());
	}
}
