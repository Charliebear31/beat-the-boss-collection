using System;
using System.Collections;
using UnityEngine;

public class BubbleScript : MonoBehaviour
{
	public SpriteText bubbleText;

	private bool followBoss;

	public Transform bossTransform;

	private float X_OFFSSET;

	private float Y_OFFSSET = 0.6f;

	private bool isFadeingOut;

	private bool isFadeingIn;

	private void Start()
	{
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(ChangedLanguageHandler));
		SetFont();
	}

	private void ChangedLanguageHandler(Language iLanguage)
	{
		SetFont();
	}

	private void SetFont()
	{
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetBossTalkBubbleFont(bubbleText);
	}

	public void SetBossTransform(Transform iBossTransform)
	{
		bossTransform = iBossTransform;
	}

	private void Update()
	{
		if (followBoss)
		{
			if (bossTransform == null)
			{
				if (PlayScene.instance.GetCurrentBoss() != null)
				{
					bossTransform = PlayScene.instance.GetCurrentBoss().head.transform;
				}
			}
			else
			{
				float num = 2f;
				Vector3 b = new Vector3(bossTransform.position.x + X_OFFSSET, bossTransform.position.y + Y_OFFSSET, -2f);
				Vector3 position = Vector3.Slerp(base.transform.position, b, Time.deltaTime * num);
				base.transform.position = position;
			}
		}
		CheckForTouches();
	}

	private void CheckForTouches()
	{
		bool flag = false;
		Vector3 vector = Vector3.zero;
		for (int i = 0; i < Input.touches.Length; i++)
		{
			Touch touch = Input.GetTouch(i);
			if (touch.phase == TouchPhase.Began)
			{
				flag = true;
				vector = GHTool.GetWorldPos(touch.position);
			}
		}
		if (Input.GetMouseButtonDown(0))
		{
			flag = true;
			vector = GHTool.GetWorldPos(Input.mousePosition);
		}
		if (flag)
		{
			float num = 0.4f;
			float num2 = 0.25f;
			if (Mathf.Abs(base.transform.position.x - vector.x) < num && Mathf.Abs(base.transform.position.y - vector.y) < num2)
			{
				FadeOutText();
			}
		}
	}

	public void SetText(string iText)
	{
		bubbleText.Text = iText;
		followBoss = true;
		StopCoroutine("StopFollowingBoss");
		StartCoroutine("StopFollowingBoss");
	}

	private IEnumerator StopFollowingBoss()
	{
		yield return new WaitForSeconds(BossScript.DEFAULT_EXPRESSION_DUR + 2f);
		followBoss = false;
	}

	public void FadeInText()
	{
		FadeInText(0.3f);
	}

	public void FadeInText(float iDur)
	{
		if (isFadeingIn)
		{
			return;
		}
		if (!GameModel.canDoFading)
		{
			float a = 1f;
			Color color = bubbleText.Color;
			color.a = a;
			bubbleText.Color = color;
			tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
			Color color2 = component.color;
			color2.a = a;
			component.color = color2;
		}
		else
		{
			isFadeingIn = true;
			GHTool.FadeTo(base.gameObject, 1f, iDur);
			if (bubbleText != null)
			{
				GHTool.FadeText(bubbleText, 1f, iDur);
				StartCoroutine(DoneFadeInText(iDur));
			}
		}
	}

	private IEnumerator DoneFadeInText(float iDur)
	{
		yield return new WaitForSeconds(iDur + 0.001f);
		isFadeingIn = false;
		GetComponent<Collider>().enabled = true;
	}

	public void FadeOutText()
	{
		FadeOutText(0.3f);
	}

	public void FadeOutText(float iDur)
	{
		if (isFadeingOut)
		{
			return;
		}
		if (!GameModel.canDoFading)
		{
			float a = 0f;
			Color color = bubbleText.Color;
			color.a = a;
			bubbleText.Color = color;
			tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
			Color color2 = component.color;
			color2.a = a;
			component.color = color2;
		}
		else
		{
			GHTool.FadeTo(base.gameObject, 0f, iDur);
			if (bubbleText != null)
			{
				GHTool.FadeText(bubbleText, 0f, iDur);
				isFadeingOut = true;
				StartCoroutine(DoneFadeOutText(iDur));
			}
		}
	}

	private IEnumerator DoneFadeOutText(float iDur)
	{
		yield return new WaitForSeconds(iDur + 0.001f);
		GetComponent<Collider>().enabled = false;
		isFadeingOut = false;
	}
}
