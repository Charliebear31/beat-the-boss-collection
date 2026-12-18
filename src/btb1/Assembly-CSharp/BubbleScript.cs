using System.Collections;
using UnityEngine;

public class BubbleScript : MonoBehaviour
{
	public SpriteText bubbleText;

	private bool followBoss;

	public Transform bossTransform;

	private float X_OFFSSET;

	private float Y_OFFSSET = 1.3f;

	private bool isFadeingOut;

	private bool isFadeingIn;

	private Language currentBubbleLang;

	private void Start()
	{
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
				if (GameController.instance.currentBossRef != null)
				{
					bossTransform = GameController.instance.currentBossRef.head.transform;
				}
			}
			else
			{
				float num = 2f;
				Vector3 to = new Vector3(bossTransform.position.x + X_OFFSSET, bossTransform.position.y + Y_OFFSSET, -2f);
				Vector3 position = Vector3.Slerp(base.transform.position, to, Time.deltaTime * num);
				base.transform.position = position;
			}
		}
		CheckForTouches();
	}

	private void CheckForTouches()
	{
		if (GameController.instance.IsMenuOpen())
		{
			return;
		}
		bool flag = false;
		Vector3 vector = Vector3.zero;
		for (int i = 0; i < Input.touches.Length; i++)
		{
			Touch touch = Input.GetTouch(i);
			if (touch.phase == TouchPhase.Began)
			{
				flag = true;
				vector = GameController.instance.ghTool.GetWorldPos(touch.position);
			}
		}
		if (Input.GetMouseButtonDown(0))
		{
			flag = true;
			vector = GameController.instance.ghTool.GetWorldPos(Input.mousePosition);
		}
		if (flag)
		{
			float num = 1.08f;
			float num2 = 0.69f;
			if (Mathf.Abs(base.transform.position.x - vector.x) < num && Mathf.Abs(base.transform.position.y - vector.y) < num2)
			{
				FadeOutText();
			}
		}
	}

	public void SetText(string iText)
	{
		if (currentBubbleLang != GameController.instance.playerLanguage)
		{
			currentBubbleLang = GameController.instance.playerLanguage;
			bubbleText.SetFont(GameController.instance.fontController.GetBubbleFont(), GameController.instance.fontController.GetBubbleMaterial());
			bubbleText.SetCharacterSize(GameController.instance.fontController.GetBubbleFontSize());
		}
		bubbleText.Text = iText;
		followBoss = true;
		StopCoroutine("StopFollowingBoss");
		StartCoroutine("StopFollowingBoss");
	}

	private IEnumerator StopFollowingBoss()
	{
		yield return new WaitForSeconds(GHConst.BUBBLE_FADE_TIME + 2f);
		followBoss = false;
	}

	public void FadeInText()
	{
		FadeInText(0.3f);
	}

	public void FadeInText(float iDur)
	{
		if (!isFadeingIn)
		{
			isFadeingIn = true;
			GameController.instance.ghTool.FadeTo(base.gameObject, 1f, iDur);
			if (bubbleText != null)
			{
				Color dest = new Color(bubbleText.Color.r, bubbleText.Color.g, bubbleText.Color.b, 1f);
				FadeTextAlpha.Do(bubbleText, EZAnimation.ANIM_MODE.To, dest, EZAnimation.GetInterpolator(EZAnimation.EASING_TYPE.Linear), iDur, 0f, null, null);
				StartCoroutine(DoneFadeInText(iDur));
			}
		}
	}

	private IEnumerator DoneFadeInText(float iDur)
	{
		yield return new WaitForSeconds(iDur + 0.001f);
		isFadeingIn = false;
	}

	public void FadeOutText()
	{
		FadeOutText(0.3f);
	}

	public void FadeOutText(float iDur)
	{
		if (!isFadeingOut)
		{
			GameController.instance.ghTool.FadeTo(base.gameObject, 0f, iDur);
			if (bubbleText != null)
			{
				Color dest = new Color(bubbleText.Color.r, bubbleText.Color.g, bubbleText.Color.b, 0f);
				FadeTextAlpha.Do(bubbleText, EZAnimation.ANIM_MODE.To, dest, EZAnimation.GetInterpolator(EZAnimation.EASING_TYPE.Linear), iDur, 0f, null, null);
				isFadeingOut = true;
				StartCoroutine(DoneFadeOutText(iDur));
			}
		}
	}

	private IEnumerator DoneFadeOutText(float iDur)
	{
		yield return new WaitForSeconds(iDur + 0.001f);
		isFadeingOut = false;
	}
}
