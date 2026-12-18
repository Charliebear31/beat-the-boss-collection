using System;
using System.Collections;
using UnityEngine;

public class GenericLWFScript : MonoBehaviour
{
	public GenericLWFSprite lwfSprite;

	public bool overridePos;

	public Vector3 defaultPos = Vector3.zero;

	public Vector3 iPadPos = Vector3.zero;

	public bool looped = true;

	protected virtual void Awake()
	{
		if (lwfSprite == null)
		{
			Debug.LogError("No LWF sprite found for <" + base.gameObject.name + ">");
			return;
		}
		GenericLWFSprite genericLWFSprite = lwfSprite;
		genericLWFSprite.animationCompleteDelegate = (LWFSprite.LWFAnimationCompleteDelegate)Delegate.Combine(genericLWFSprite.animationCompleteDelegate, new LWFSprite.LWFAnimationCompleteDelegate(AnimationCompleteHandler));
		if (overridePos)
		{
			if (GameModel.IsIPad())
			{
				base.transform.localPosition = iPadPos;
			}
			else
			{
				base.transform.localPosition = defaultPos;
			}
		}
		if (lwfSprite.playOnStart)
		{
			PlayAnimation();
		}
		else
		{
			StopAnimation();
		}
	}

	public virtual void PlayAnimation()
	{
		if (lwfSprite == null)
		{
			Debug.LogError("No LWF sprite found for <" + base.gameObject.name + ">");
			return;
		}
		base.gameObject.SetActive(value: true);
		if (!lwfSprite.IsInitialized())
		{
			StopCoroutine("WaitForInit");
			StartCoroutine("WaitForInit");
		}
		else if (looped)
		{
			lwfSprite.PlayLoopedClip(0, lwfSprite.meshes.Length - 1);
		}
		else
		{
			lwfSprite.PlayClipOnce(0, lwfSprite.meshes.Length - 1);
		}
	}

	protected IEnumerator WaitForInit()
	{
		if (!lwfSprite.IsInitialized())
		{
			yield return new WaitForSeconds(0.05f);
		}
		PlayAnimation();
	}

	public virtual void StopAnimation()
	{
		if (lwfSprite == null)
		{
			Debug.LogError("No LWF sprite found for <" + base.gameObject.name + ">");
			return;
		}
		lwfSprite.Stop();
		base.gameObject.SetActive(value: false);
	}

	protected virtual void AnimationCompleteHandler(int startFrame, int endFrame)
	{
		if (!looped)
		{
			base.gameObject.SetActive(value: false);
		}
	}

	protected virtual void OnDestroy()
	{
		if (lwfSprite != null)
		{
			GenericLWFSprite genericLWFSprite = lwfSprite;
			genericLWFSprite.animationCompleteDelegate = (LWFSprite.LWFAnimationCompleteDelegate)Delegate.Remove(genericLWFSprite.animationCompleteDelegate, new LWFSprite.LWFAnimationCompleteDelegate(AnimationCompleteHandler));
		}
	}
}
