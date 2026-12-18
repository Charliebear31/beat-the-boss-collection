using System;
using System.Collections;
using UnityEngine;

public class WeaponLWFScript : MonoBehaviour
{
	public WeaponLWFSprite lwfSprite;

	public WeaponLWFSprite.Animations defaultAnimation;

	public bool overridePos;

	public Vector3 defaultPos = Vector3.zero;

	public Vector3 iPadPos = Vector3.zero;

	public bool looped = true;

	public WeaponLWFSprite.Animations currentAnimation { get; protected set; }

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

	public virtual void PlayAnimation(WeaponLWFSprite.Animations animation, bool loop)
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
		currentAnimation = WeaponLWFSprite.Animations.None;
		base.gameObject.SetActive(value: false);
	}

	public virtual void RegisterWeaponActiveDelegate(WeaponLWFSprite.WeaponActiveDelegate handler)
	{
		if (lwfSprite != null)
		{
			WeaponLWFSprite weaponLWFSprite = lwfSprite;
			weaponLWFSprite.weaponActiveDelegate = (WeaponLWFSprite.WeaponActiveDelegate)Delegate.Combine(weaponLWFSprite.weaponActiveDelegate, handler);
		}
	}

	public virtual void UnregisterWeaponActiveDelegate(WeaponLWFSprite.WeaponActiveDelegate handler)
	{
		if (lwfSprite != null)
		{
			WeaponLWFSprite weaponLWFSprite = lwfSprite;
			weaponLWFSprite.weaponActiveDelegate = (WeaponLWFSprite.WeaponActiveDelegate)Delegate.Remove(weaponLWFSprite.weaponActiveDelegate, handler);
		}
	}

	public virtual void RegisterAnimationCompleteDelegate(LWFSprite.LWFAnimationCompleteDelegate handler)
	{
		if (lwfSprite != null)
		{
			WeaponLWFSprite weaponLWFSprite = lwfSprite;
			weaponLWFSprite.animationCompleteDelegate = (LWFSprite.LWFAnimationCompleteDelegate)Delegate.Combine(weaponLWFSprite.animationCompleteDelegate, handler);
		}
	}

	public virtual void UnregisterWeaponActiveDelegate(LWFSprite.LWFAnimationCompleteDelegate handler)
	{
		if (lwfSprite != null)
		{
			WeaponLWFSprite weaponLWFSprite = lwfSprite;
			weaponLWFSprite.animationCompleteDelegate = (LWFSprite.LWFAnimationCompleteDelegate)Delegate.Remove(weaponLWFSprite.animationCompleteDelegate, handler);
		}
	}
}
