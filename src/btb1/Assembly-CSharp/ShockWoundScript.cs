using System.Collections;
using UnityEngine;

public class ShockWoundScript : WoundScript
{
	public GameObject bonesGO;

	private bool isShocking;

	private bool doMoreShock;

	protected override void Start()
	{
		StartCoroutine(Blink());
	}

	protected override void Update()
	{
	}

	private IEnumerator Blink()
	{
		float fadeTime = 0f;
		float showBlackTime = 0.05f;
		float showBoneTime = 0.2f;
		isShocking = true;
		while (isShocking)
		{
			yield return new WaitForSeconds(showBoneTime);
			GameController.instance.ghTool.FadeTo(bonesGO, 0f, fadeTime);
			yield return new WaitForSeconds(showBlackTime + fadeTime);
			GameController.instance.ghTool.FadeTo(bonesGO, 1f, fadeTime);
			if (!doMoreShock)
			{
				isShocking = false;
				continue;
			}
			isShocking = true;
			doMoreShock = false;
		}
		isShocking = false;
		float waitTime = 0.8f;
		float fasterRate = 0.5f;
		yield return new WaitForSeconds(fadeTime + 0.1f);
		GameController.instance.ghTool.FadeTo(bonesGO, 0f, 0.2f);
		GameController.instance.ghTool.FadeTo(base.gameObject, 0f, 0.2f);
		yield return new WaitForSeconds(waitTime);
		GameController.instance.ghTool.FadeTo(bonesGO, 1f, fadeTime * fasterRate);
		GameController.instance.ghTool.FadeTo(base.gameObject, 1f, fadeTime * fasterRate);
		yield return new WaitForSeconds((showBoneTime + fadeTime) * fasterRate);
		GameController.instance.ghTool.FadeTo(bonesGO, 0f, fadeTime * fasterRate);
		yield return new WaitForSeconds((showBlackTime + fadeTime) * fasterRate);
		GameController.instance.ghTool.FadeTo(bonesGO, 1f, fadeTime * fasterRate);
		yield return new WaitForSeconds((showBoneTime + fadeTime) * fasterRate);
		GameController.instance.ghTool.FadeTo(bonesGO, 0f, 0.1f);
		GameController.instance.ghTool.FadeTo(base.gameObject, 0f, 0.1f);
		yield return new WaitForSeconds(0.7f);
		Object.Destroy(base.gameObject);
	}

	public void DoMoreShock()
	{
		MonoBehaviour.print("do more shock, is shocking:" + isShocking);
		if (isShocking)
		{
			doMoreShock = true;
			return;
		}
		StopAllCoroutines();
		StartCoroutine(Blink());
	}
}
