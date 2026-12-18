using System.Collections;
using UnityEngine;

public class StageAquariumScript : StageScript
{
	public GameObject[] FishLWF;

	public float fishLifetime = 15f;

	public float fishFrequency = 20f;

	public StageObjectLWFScript SharkLWF;

	protected override void Start()
	{
		base.Start();
		StartCoroutine(RepeatFishAnimation());
		StartCoroutine(RepeatSharkAnimation());
	}

	private IEnumerator RepeatFishAnimation()
	{
		if (FishLWF == null)
		{
			yield break;
		}
		yield return new WaitForSeconds(3f);
		while (base.gameObject.activeSelf)
		{
			int index = Random.Range(0, FishLWF.Length);
			float direction = 1 - 2 * Random.Range(0, 2);
			float max_Y2 = PlayScene.instance.mainCamera.orthographicSize;
			float max_X = PlayScene.instance.mainCamera.aspect * max_Y2 + 0.5f;
			max_Y2 -= 0.2f;
			Vector3 startPOS = new Vector3(direction * max_X, Random.Range(0f - max_Y2, max_Y2), 0f);
			Vector3 endPOS = startPOS;
			endPOS.x *= -1f;
			FishLWF[index].transform.localPosition = startPOS;
			Vector3 newScale = FishLWF[index].transform.localScale;
			newScale.x = Mathf.Abs(newScale.x) * direction;
			FishLWF[index].transform.localScale = newScale;
			FishLWF[index].SetActive(value: true);
			EZAnimation.EASING_TYPE type = EZAnimation.EASING_TYPE.Default;
			float randomValue = Random.value;
			if (randomValue < 0.25f)
			{
				type = EZAnimation.EASING_TYPE.QuadraticOutIn;
			}
			else if (randomValue < 0.5f)
			{
				type = EZAnimation.EASING_TYPE.SinusoidalOutIn;
			}
			GHTool.MoveTo(FishLWF[index].gameObject, endPOS, type, fishLifetime, 0f);
			yield return new WaitForSeconds(fishFrequency);
			FishLWF[index].gameObject.SetActive(value: false);
		}
	}

	private IEnumerator RepeatSharkAnimation()
	{
		if (SharkLWF == null)
		{
			yield break;
		}
		float max_X = PlayScene.instance.mainCamera.aspect * PlayScene.instance.mainCamera.orthographicSize + 0.5f;
		float default_Y = 0.35f;
		float default_Z = SharkLWF.transform.localPosition.z;
		Vector3 SharkPosLeft = new Vector3(0f - max_X, default_Y, default_Z);
		Vector3 SharkPosRight = new Vector3(max_X, default_Y, default_Z);
		float SharkDirection = 1f;
		float SharkDuration = 20f;
		float TimeBetweenSharks = 30f;
		while (base.gameObject.activeSelf)
		{
			yield return new WaitForSeconds(TimeBetweenSharks * Random.Range(0.8f, 1.2f));
			Vector3 startPOS = SharkPosRight;
			Vector3 endPOS = SharkPosLeft;
			if (SharkDirection < 0f)
			{
				startPOS = SharkPosLeft;
				endPOS = SharkPosRight;
			}
			SharkLWF.transform.localPosition = startPOS;
			Vector3 newScale = SharkLWF.transform.localScale;
			newScale.x = Mathf.Abs(newScale.x) * SharkDirection;
			SharkLWF.transform.localScale = newScale;
			SharkLWF.PlayAnimation();
			float sharkTime = SharkDuration * Random.Range(0.8f, 1.2f);
			GHTool.MoveTo(SharkLWF.gameObject, endPOS, sharkTime);
			yield return new WaitForSeconds(sharkTime);
			SharkLWF.StopAnimation();
			SharkDirection *= -1f;
		}
	}
}
