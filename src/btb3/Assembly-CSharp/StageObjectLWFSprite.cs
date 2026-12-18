using System;
using System.Collections.Generic;
using UnityEngine;

public class StageObjectLWFSprite : GenericLWFSprite
{
	public new delegate void LWFAnimationCompleteDelegate(GameObject gameObject, Animations currentAnimation);

	public delegate void ObjectActiveDelegate(GameObject gameObject, bool isActive);

	public enum Animations
	{
		None = -1,
		Anim0,
		Anim1,
		Anim2,
		Anim3,
		Anim4,
		Anim5,
		Anim6,
		Anim7,
		Anim8,
		Anim9,
		Anim10,
		Anim11,
		Anim12,
		Anim13,
		Anim14,
		Anim15,
		Anim16
	}

	protected class LWFAnimationInfo
	{
		public Animations animation;

		public int startFrame;

		public int frameCount;

		public int hitStart;

		public int hitDuration;

		public LWFAnimationInfo(Animations ani, int strt, int cnt)
		{
			animation = ani;
			startFrame = strt;
			frameCount = cnt;
			hitStart = 0;
			hitDuration = 0;
		}

		public void SetHitInfo(int start, int duration)
		{
			hitStart = start;
			hitDuration = duration;
		}
	}

	public new LWFAnimationCompleteDelegate animationCompleteDelegate;

	public ObjectActiveDelegate objectActiveDelegate;

	protected bool isActive;

	protected Animations currentAnimation;

	protected LWFAnimationInfo currentAnimationInfo;

	protected bool infoInitialized;

	protected Dictionary<Animations, LWFAnimationInfo> animations;

	protected static Dictionary<string, Dictionary<Animations, LWFAnimationInfo>> allStageAnimations = new Dictionary<string, Dictionary<Animations, LWFAnimationInfo>>();

	public void InitializeAnimationFlags()
	{
		if (allStageAnimations.ContainsKey(animationBytesPath))
		{
			this.animations = allStageAnimations[animationBytesPath];
			return;
		}
		this.animations = new Dictionary<Animations, LWFAnimationInfo>();
		string text = animationBytesPath.Remove(animationBytesPath.LastIndexOf("/") + 1) + "AnimationFlags";
		TextAsset textAsset = (TextAsset)Resources.Load(text, typeof(TextAsset));
		if (textAsset == null)
		{
			return;
		}
		string text2 = textAsset.text;
		string[] array = text2.Split('\n');
		foreach (string text3 in array)
		{
			if (text3.Trim() == string.Empty)
			{
				continue;
			}
			string[] array2 = GHTool.ParseRow(text3);
			string text4 = array2[0].Trim();
			bool flag = false;
			string text5 = "_Hit";
			if (text4.EndsWith(text5))
			{
				text4 = text4.Remove(text4.Length - text5.Length);
				flag = true;
			}
			object @enum = GetEnum(typeof(Animations), text4);
			if (@enum == null)
			{
				if (GameModel.isTestMode)
				{
					Debug.LogWarning(text4 + " is not found in CharacterAnimations");
				}
				continue;
			}
			Animations animations = (Animations)@enum;
			int num = Convert.ToInt32(array2[1]);
			int num2 = Convert.ToInt32(array2[2]);
			if (flag)
			{
				if (this.animations.ContainsKey(animations))
				{
					this.animations[animations].SetHitInfo(num, num2);
				}
				else
				{
					Debug.LogError("Parsing error in <" + text + ">");
				}
				continue;
			}
			LWFAnimationInfo value = new LWFAnimationInfo(animations, num, num2);
			Animations key = animations;
			if (!this.animations.ContainsKey(key))
			{
				this.animations.Add(key, value);
			}
		}
		allStageAnimations[animationBytesPath] = this.animations;
		infoInitialized = true;
	}

	protected object GetEnum(Type enumType, string value1)
	{
		if (Enum.IsDefined(enumType, value1))
		{
			return Enum.Parse(enumType, value1);
		}
		return null;
	}

	protected virtual void Awake()
	{
		infoInitialized = false;
		isActive = false;
		InitializeAnimationFlags();
		base.animationCompleteDelegate = (LWFSprite.LWFAnimationCompleteDelegate)Delegate.Combine(base.animationCompleteDelegate, new LWFSprite.LWFAnimationCompleteDelegate(animationCompleteHandler));
	}

	protected virtual void animationCompleteHandler(int startFrame, int endFrame)
	{
		if (animationCompleteDelegate != null)
		{
			animationCompleteDelegate(base.gameObject, currentAnimation);
		}
	}

	protected override void Update()
	{
		base.Update();
		if (!isPlaying || !infoInitialized)
		{
			return;
		}
		if (currentAnimationInfo == null)
		{
			currentAnimationInfo = GetLWFAnimationInfo(currentAnimation);
		}
		if (currentAnimationInfo == null)
		{
			return;
		}
		int hitStart = currentAnimationInfo.hitStart;
		int num = hitStart + currentAnimationInfo.hitDuration;
		if (!isActive && base.currentFrame >= hitStart && base.currentFrame < num)
		{
			isActive = true;
			if (objectActiveDelegate != null)
			{
				objectActiveDelegate(base.gameObject, isActive: true);
			}
		}
		else if (isActive && (base.currentFrame < hitStart || base.currentFrame >= num))
		{
			isActive = false;
			if (objectActiveDelegate != null)
			{
				objectActiveDelegate(base.gameObject, isActive: false);
			}
		}
	}

	public void PlayAnimation(Animations anim, bool looped)
	{
		LWFAnimationInfo lWFAnimationInfo = GetLWFAnimationInfo(anim);
		if (lWFAnimationInfo == null)
		{
			if (looped)
			{
				PlayLoopedClip(0, meshes.Length - 1);
			}
			else
			{
				PlayClipOnce(0, meshes.Length - 1);
			}
		}
		else if (looped)
		{
			PlayLoopedClip(lWFAnimationInfo.startFrame, lWFAnimationInfo.frameCount);
		}
		else
		{
			PlayClipOnce(lWFAnimationInfo.startFrame, lWFAnimationInfo.frameCount);
		}
		currentAnimation = anim;
		currentAnimationInfo = lWFAnimationInfo;
	}

	protected LWFAnimationInfo GetLWFAnimationInfo(Animations anim)
	{
		animations.TryGetValue(anim, out var value);
		return value;
	}
}
