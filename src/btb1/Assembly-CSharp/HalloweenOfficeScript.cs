using System.Collections;
using UnityEngine;

public class HalloweenOfficeScript : MonoBehaviour
{
	public GameObject spiderSprite;

	public GameObject stringSprite;

	public GameObject RIPSprite;

	private bool isUp;

	private float animationDur = 20f;

	private float moveY = 0.2f;

	private float bigScale = 2f;

	private float stopWait = 5f;

	private void Start()
	{
		StartCoroutine(PlaySpiderAnimation());
		if (GameController.instance.deviceType == DeviceType.iPad)
		{
			RIPSprite.transform.position = new Vector3(-3.11f, -2.03f, 0f);
		}
	}

	private IEnumerator PlaySpiderAnimation()
	{
		while (true)
		{
			if (isUp)
			{
				GHUtility.MoveBy(spiderSprite, new Vector3(0f, moveY * 2f, 0f), animationDur);
				GHUtility.MoveBy(stringSprite, new Vector3(0f, moveY, 0f), animationDur);
				GHUtility.ScaleTo(stringSprite, new Vector3(1f, 1f, 1f), animationDur);
			}
			else
			{
				GHUtility.MoveBy(spiderSprite, new Vector3(0f, (0f - moveY) * 2f, 0f), animationDur);
				GHUtility.MoveBy(stringSprite, new Vector3(0f, 0f - moveY, 0f), animationDur);
				GHUtility.ScaleTo(stringSprite, new Vector3(1f, bigScale, 1f), animationDur);
			}
			yield return new WaitForSeconds(animationDur + stopWait);
			new MessageCreateCoins(1f, spiderSprite.transform);
			isUp = !isUp;
		}
	}

	private void Update()
	{
	}
}
