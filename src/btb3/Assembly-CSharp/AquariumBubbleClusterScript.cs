using System.Collections;
using UnityEngine;

public class AquariumBubbleClusterScript : MonoBehaviour
{
	public GameObject[] bubbles;

	public Vector3 startPos = Vector3.zero;

	public Vector3 defaultScale = Vector3.one;

	protected float x_variance = 0.05f;

	protected float y_variance = 0.2f;

	protected float activeChance = 0.7f;

	protected float max_Y = 2f;

	protected float bubbleLifetime = 12f;

	protected void Awake()
	{
		base.transform.position = GHConst.POS_OFF_SCREEN;
	}

	protected void Start()
	{
		StartCoroutine(RepeatClusterAnimation());
	}

	protected IEnumerator RepeatClusterAnimation()
	{
		yield return new WaitForSeconds(1f);
		while (base.gameObject.activeSelf)
		{
			RandomizeBubbleCluster();
			yield return new WaitForSeconds(2f);
			yield return new WaitForSeconds(Random.Range(0f, bubbleLifetime * 2f));
			float lifeTime = bubbleLifetime * Random.Range(0.8f, 1.2f);
			PlayAnimation(lifeTime);
			yield return new WaitForSeconds(lifeTime);
		}
	}

	protected void RandomizeBubbleCluster()
	{
		base.transform.position = GHConst.POS_OFF_SCREEN;
		GameObject[] array = bubbles;
		foreach (GameObject gameObject in array)
		{
			if (Random.value < activeChance)
			{
				RandomizeBubble(gameObject);
			}
			else
			{
				gameObject.SetActive(value: false);
			}
		}
	}

	protected void RandomizeBubble(GameObject bubble)
	{
		Vector3 localPosition = bubble.transform.localPosition;
		localPosition.x += x_variance * Random.Range(-1f, 1f);
		localPosition.y += y_variance * Random.Range(-1f, 1f);
		bubble.transform.localPosition = localPosition;
		bubble.transform.localScale = defaultScale * Random.Range(0.5f, 2f);
		StartCoroutine(RandomizeBubbleStart(bubble));
	}

	protected IEnumerator RandomizeBubbleStart(GameObject bubble)
	{
		bubble.SetActive(value: false);
		yield return new WaitForSeconds(Random.Range(0f, 2f));
		bubble.SetActive(value: true);
	}

	public void PlayAnimation(float lifeTime)
	{
		GHTool.StopAnimation(base.gameObject);
		base.transform.localPosition = startPos;
		Vector3 localPosition = base.transform.localPosition;
		localPosition.y = max_Y;
		GHTool.MoveTo(base.gameObject, localPosition, lifeTime);
	}
}
