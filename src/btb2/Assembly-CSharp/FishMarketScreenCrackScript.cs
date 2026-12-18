using System.Collections;
using UnityEngine;

public class FishMarketScreenCrackScript : MonoBehaviour
{
	public float destroyTime = 5f;

	public float fadeTime = 1f;

	private void Start()
	{
		StartCoroutine(fadeCrack());
	}

	private IEnumerator fadeCrack()
	{
		yield return new WaitForSeconds(destroyTime);
		float timer = fadeTime;
		tk2dSprite sprite = base.gameObject.GetComponent<tk2dSprite>();
		if (sprite != null)
		{
			while (timer > 0f)
			{
				Color tempColor = sprite.color;
				float deltaTime = Time.deltaTime;
				tempColor.a -= fadeTime * deltaTime;
				sprite.color = tempColor;
				timer -= deltaTime;
				yield return new WaitForSeconds(deltaTime);
			}
		}
		Object.Destroy(base.gameObject);
	}
}
