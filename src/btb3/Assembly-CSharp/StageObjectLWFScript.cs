using System;
using System.Collections;
using UnityEngine;

public class StageObjectLWFScript : MonoBehaviour
{
	public StageObjectLWFSprite lwfSprite;

	public StageObjectLWFSprite.Animations defaultAnimation;

	public bool overridePos;

	public Vector3 defaultPos = Vector3.zero;

	public Vector3 iPadPos = Vector3.zero;

	public bool looped = true;

	public StageObjectLWFSprite.Animations currentAnimation { get; protected set; }

	protected virtual void Awake()
	{
		if (lwfSprite == null)
		{
			Debug.LogError("No LWF sprite found for <" + base.gameObject.name + ">");
			return;
		}
		currentAnimation = defaultAnimation;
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
			PlayAnimation(defaultAnimation, looped);
		}
		else
		{
			StopAnimation();
		}
	}

	public virtual void PlayAnimation()
	{
		PlayAnimation(currentAnimation, looped);
	}

	public virtual void PlayAnimation(StageObjectLWFSprite.Animations animation)
	{
		PlayAnimation(animation, looped);
	}

	public virtual void PlayAnimation(StageObjectLWFSprite.Animations animation, bool loop)
	{
		if (lwfSprite == null)
		{
			Debug.LogError("No LWF sprite found for <" + base.gameObject.name + ">");
			return;
		}
		base.gameObject.SetActive(value: true);
		currentAnimation = animation;
		looped = loop;
		if (!lwfSprite.IsInitialized())
		{
			StopCoroutine("WaitForInit");
			StartCoroutine("WaitForInit");
		}
		else
		{
			lwfSprite.PlayAnimation(animation, loop);
		}
	}

	protected IEnumerator WaitForInit()
	{
		if (!lwfSprite.IsInitialized())
		{
			yield return new WaitForSeconds(0.05f);
		}
		PlayAnimation(currentAnimation, looped);
	}

	public virtual void StopAnimation()
	{
		if (lwfSprite == null)
		{
			Debug.LogError("No LWF sprite found for <" + base.gameObject.name + ">");
			return;
		}
		lwfSprite.Stop();
		currentAnimation = StageObjectLWFSprite.Animations.None;
		base.gameObject.SetActive(value: false);
	}

	public virtual void RegisterObjectActiveDelegate(StageObjectLWFSprite.ObjectActiveDelegate handler)
	{
		if (lwfSprite != null)
		{
			StageObjectLWFSprite stageObjectLWFSprite = lwfSprite;
			stageObjectLWFSprite.objectActiveDelegate = (StageObjectLWFSprite.ObjectActiveDelegate)Delegate.Combine(stageObjectLWFSprite.objectActiveDelegate, handler);
		}
	}

	public virtual void UnregisterObjectActiveDelegate(StageObjectLWFSprite.ObjectActiveDelegate handler)
	{
		if (lwfSprite != null)
		{
			StageObjectLWFSprite stageObjectLWFSprite = lwfSprite;
			stageObjectLWFSprite.objectActiveDelegate = (StageObjectLWFSprite.ObjectActiveDelegate)Delegate.Remove(stageObjectLWFSprite.objectActiveDelegate, handler);
		}
	}

	public virtual void RegisterAnimationCompleteDelegate(StageObjectLWFSprite.LWFAnimationCompleteDelegate handler)
	{
		if (lwfSprite != null)
		{
			StageObjectLWFSprite stageObjectLWFSprite = lwfSprite;
			stageObjectLWFSprite.animationCompleteDelegate = (StageObjectLWFSprite.LWFAnimationCompleteDelegate)Delegate.Combine(stageObjectLWFSprite.animationCompleteDelegate, handler);
		}
	}

	public virtual void UnregisterWeaponActiveDelegate(StageObjectLWFSprite.LWFAnimationCompleteDelegate handler)
	{
		if (lwfSprite != null)
		{
			StageObjectLWFSprite stageObjectLWFSprite = lwfSprite;
			stageObjectLWFSprite.animationCompleteDelegate = (StageObjectLWFSprite.LWFAnimationCompleteDelegate)Delegate.Remove(stageObjectLWFSprite.animationCompleteDelegate, handler);
		}
	}
}
