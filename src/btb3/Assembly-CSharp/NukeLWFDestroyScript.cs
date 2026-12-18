using System;
using UnityEngine;

public class NukeLWFDestroyScript : MonoBehaviour
{
	private LWFSprite lwfSprite;

	private void Start()
	{
		lwfSprite = GetComponent<LWFSprite>();
		if (lwfSprite != null)
		{
			lwfSprite.SetTickRate(0.05f);
			LWFSprite lWFSprite = lwfSprite;
			lWFSprite.animationCompleteDelegate = (LWFSprite.LWFAnimationCompleteDelegate)Delegate.Combine(lWFSprite.animationCompleteDelegate, new LWFSprite.LWFAnimationCompleteDelegate(KillMe));
		}
	}

	private void KillMe(int startFrame, int endFrame)
	{
		UnityEngine.Object.Destroy(base.gameObject);
	}
}
