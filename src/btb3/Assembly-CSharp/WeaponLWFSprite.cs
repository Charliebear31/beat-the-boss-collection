using System;
using System.Collections.Generic;
using UnityEngine;

public class WeaponLWFSprite : GenericLWFSprite
{
	public delegate void WeaponActiveDelegate(bool isActive);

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
		Anim9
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

	public WeaponID weaponID;

	public WeaponActiveDelegate weaponActiveDelegate;

	protected bool isActive;

	protected Animations currentAnimation;

	protected LWFAnimationInfo currentAnimationInfo;

	protected bool infoInitialized;

	protected Dictionary<Animations, LWFAnimationInfo> animations;

	protected static Dictionary<WeaponID, Dictionary<Animations, LWFAnimationInfo>> allWeaponAnimations = new Dictionary<WeaponID, Dictionary<Animations, LWFAnimationInfo>>();

	public void InitializeAnimationFlags()
	{
		if (allWeaponAnimations.ContainsKey(weaponID))
		{
			this.animations = allWeaponAnimations[weaponID];
			return;
		}
		this.animations = new Dictionary<Animations, LWFAnimationInfo>();
		string text = animationBytesPath.Remove(animationBytesPath.LastIndexOf("/") + 1) + "AnimationFlags";
		TextAsset textAsset = (TextAsset)Resources.Load(text, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Failed to load animation flag file <" + text + ">.");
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
		allWeaponAnimations[weaponID] = this.animations;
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
	}

	protected override void Update()
	{
		base.Update();
		if (!isPlaying)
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
			if (weaponActiveDelegate != null)
			{
				weaponActiveDelegate(isActive: true);
			}
		}
		else if (isActive && (base.currentFrame < hitStart || base.currentFrame >= num))
		{
			isActive = false;
			if (weaponActiveDelegate != null)
			{
				weaponActiveDelegate(isActive: false);
			}
		}
	}

	public void PlayAnimation(Animations anim, bool looped)
	{
		LWFAnimationInfo lWFAnimationInfo = GetLWFAnimationInfo(anim);
		if (lWFAnimationInfo == null)
		{
			Debug.LogError(string.Concat("<", anim, "> animation info does not exist"));
			return;
		}
		if (looped)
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
