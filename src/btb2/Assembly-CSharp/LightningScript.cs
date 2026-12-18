using System.Collections;
using UnityEngine;

public class LightningScript : MonoBehaviour
{
	private tk2dSprite lightningSprite;

	private void Start()
	{
		lightningSprite = GetComponent<tk2dSprite>();
	}

	private void OnEnable()
	{
		StartCoroutine("FlipLightningSprite");
	}

	private void OnDisable()
	{
		StopCoroutine("FlipLightningSprite");
	}

	private IEnumerator FlipLightningSprite()
	{
		while (true)
		{
			yield return new WaitForSeconds(0.05f);
			lightningSprite.FlipY = !lightningSprite.FlipY;
		}
	}
}
