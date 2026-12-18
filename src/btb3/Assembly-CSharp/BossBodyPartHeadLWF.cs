using System;
using System.Collections.Generic;
using UnityEngine;

public class BossBodyPartHeadLWF : BossBodyPartLWF
{
	private enum ExpressionAnimation
	{
		none = -1,
		NormalStart,
		NormalLoop,
		HappyStart,
		HappyLoop,
		AngryStart,
		AngryLoop,
		SadStart,
		SadLoop,
		SurprisedStart,
		SurprisedLoop,
		TauntStart,
		TauntLoop,
		DizzyStart,
		DizzyLoop,
		DeadStart,
		DeadLoop,
		PukeStart,
		PukeLoop,
		RageStart,
		RageLoop,
		LaughStart,
		LaughLoop,
		DazzledStart,
		DazzledLoop,
		HmmStart,
		HmmLoop,
		PossessedStart,
		PossessedLoop,
		DumbDumbStart,
		DumbDumbLoop,
		EheheStart,
		EheheLoop,
		OuchStart,
		OuchLoop,
		ChewStart,
		ChewLoop
	}

	private struct LWFAnimationInfo
	{
		public ExpressionAnimation animation;

		public int startFrame;

		public int frameCount;

		public LWFAnimationInfo(ExpressionAnimation ani, int strt, int cnt)
		{
			animation = ani;
			startFrame = strt;
			frameCount = cnt;
		}
	}

	public LWFSprite beardLWFSprite;

	public LWFSprite eyeBrowLWFSprite;

	public LWFSprite eyeLWFSprite;

	public LWFSprite hairLWFSprite;

	public LWFSprite hatLWFSprite;

	public LWFSprite mouthLWFSprite;

	public LWFSprite noseLWFSprite;

	public LWFSprite glassesLWFSprite;

	public BossExpression currentExpression;

	private ExpressionAnimation currentAnimation;

	protected static bool infoInitialized;

	private static Dictionary<ExpressionAnimation, LWFAnimationInfo> animations;

	private static string expressionFlagsFile = "LWFSprites/Boss/Documents/ExpressionFlags";

	private void Awake()
	{
		if (!infoInitialized)
		{
			InitializeExpressionAnimationInfo();
		}
	}

	protected override void Start()
	{
		Vector3 zero = Vector3.zero;
		zero.z = beardLWFSprite.transform.position.z;
		bodyPartLWFSprite.transform.position = body.transform.position + zero;
		hairLWFSprite.transform.position = body.transform.position + zero;
		beardLWFSprite.transform.position = body.transform.position + zero;
		eyeLWFSprite.transform.position = body.transform.position + zero;
		mouthLWFSprite.transform.position = body.transform.position + zero;
		eyeBrowLWFSprite.transform.position = body.transform.position + zero;
		noseLWFSprite.transform.position = body.transform.position + zero;
		hatLWFSprite.transform.position = body.transform.position + zero;
		glassesLWFSprite.transform.position = body.transform.position + zero;
		wound1LWFSprite.transform.position = body.transform.position + zero;
		wound2LWFSprite.transform.position = body.transform.position + zero;
		float num = 0.09f;
		bodyPartLWFSprite.transform.localPosition = new Vector3(bodyPartLWFSprite.transform.localPosition.x, bodyPartLWFSprite.transform.localPosition.y, num);
		hairLWFSprite.transform.localPosition = new Vector3(hairLWFSprite.transform.localPosition.x, hairLWFSprite.transform.localPosition.y, -0.00015f + num);
		beardLWFSprite.transform.localPosition = new Vector3(beardLWFSprite.transform.localPosition.x, beardLWFSprite.transform.localPosition.y, -0.0004f + num);
		eyeLWFSprite.transform.localPosition = new Vector3(eyeLWFSprite.transform.localPosition.x, eyeLWFSprite.transform.localPosition.y, -0.00035f + num);
		mouthLWFSprite.transform.localPosition = new Vector3(mouthLWFSprite.transform.localPosition.x, mouthLWFSprite.transform.localPosition.y, -0.0003f + num);
		eyeBrowLWFSprite.transform.localPosition = new Vector3(eyeBrowLWFSprite.transform.localPosition.x, eyeBrowLWFSprite.transform.localPosition.y, -0.00045f + num);
		noseLWFSprite.transform.localPosition = new Vector3(noseLWFSprite.transform.localPosition.x, noseLWFSprite.transform.localPosition.y, -0.0004f + num);
		hatLWFSprite.transform.localPosition = new Vector3(hatLWFSprite.transform.localPosition.x, hatLWFSprite.transform.localPosition.y, -0.00055f + num);
		glassesLWFSprite.transform.localPosition = new Vector3(glassesLWFSprite.transform.localPosition.x, glassesLWFSprite.transform.localPosition.y, -0.0006f + num);
		wound1LWFSprite.transform.localPosition = new Vector3(wound1LWFSprite.transform.localPosition.x, wound1LWFSprite.transform.localPosition.y, -0.0002f + num);
		wound2LWFSprite.transform.localPosition = new Vector3(wound2LWFSprite.transform.localPosition.x, wound2LWFSprite.transform.localPosition.y, -0.00025f + num);
	}

	public void SetBeardCustomization(BeardID beardID)
	{
		if (beardID == BeardID.None)
		{
			beardLWFSprite.GetComponent<Renderer>().material.mainTexture = Resources.Load("LWFSprites/Boss/BlankTextures/Beard/BeardLWF_sheet") as Texture2D;
			return;
		}
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Faces/Beard/", beardID, "/BeardLWF_sheet")) as Texture2D;
		if (texture2D != null)
		{
			beardLWFSprite.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public void SetEyeCustomization(EyeID eyeID)
	{
		if (eyeID == EyeID.None)
		{
			eyeLWFSprite.GetComponent<Renderer>().material.mainTexture = Resources.Load("LWFSprites/Boss/BlankTextures/Eye/EyeLWF_sheet") as Texture2D;
			return;
		}
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Faces/Eye/", eyeID, "/EyeLWF_sheet")) as Texture2D;
		if (texture2D != null)
		{
			eyeLWFSprite.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public void SetEyeBrowCustomization(EyeID eyeBrowID)
	{
		if (eyeBrowID == EyeID.None)
		{
			eyeBrowLWFSprite.GetComponent<Renderer>().material.mainTexture = Resources.Load("LWFSprites/Boss/BlankTextures/EyeBrow/EyeBrowLWF_sheet") as Texture2D;
			return;
		}
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Faces/EyeBrow/", eyeBrowID, "/EyeBrowLWF_sheet")) as Texture2D;
		if (texture2D != null)
		{
			eyeBrowLWFSprite.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public void SetHairCustomization(HairID hairID)
	{
		if (hairID == HairID.None)
		{
			hairLWFSprite.GetComponent<Renderer>().material.mainTexture = Resources.Load("LWFSprites/Boss/BlankTextures/Hair/HairLWF_sheet") as Texture2D;
			return;
		}
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Faces/Hair/", hairID, "/HairLWF_sheet")) as Texture2D;
		if (texture2D != null)
		{
			hairLWFSprite.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public void SetMouthCustomization(MouthID mouthID)
	{
		if (mouthID == MouthID.None)
		{
			mouthLWFSprite.GetComponent<Renderer>().material.mainTexture = Resources.Load("LWFSprites/Boss/BlankTextures/Mouth/MouthLWF_sheet") as Texture2D;
			return;
		}
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Faces/Mouth/", mouthID, "/MouthLWF_sheet")) as Texture2D;
		if (texture2D != null)
		{
			mouthLWFSprite.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public void SetNoseCustomization(NoseID noseID)
	{
		if (noseID == NoseID.None)
		{
			noseLWFSprite.GetComponent<Renderer>().material.mainTexture = Resources.Load("LWFSprites/Boss/BlankTextures/Nose/NoseLWF_sheet") as Texture2D;
			return;
		}
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Faces/Nose/", noseID, "/NoseLWF_sheet")) as Texture2D;
		if (texture2D != null)
		{
			noseLWFSprite.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public void SetHatCustomization(HatID hatID)
	{
		if (hatID == HatID.None)
		{
			hatLWFSprite.GetComponent<Renderer>().material.mainTexture = Resources.Load("LWFSprites/Boss/BlankTextures/Hat/HatLWF_sheet") as Texture2D;
			return;
		}
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Faces/Hat/", hatID, "/HatLWF_sheet")) as Texture2D;
		if (texture2D != null)
		{
			hatLWFSprite.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public void SetGlassesCustomization(GlassesID glassesID)
	{
		if (glassesID == GlassesID.None)
		{
			glassesLWFSprite.GetComponent<Renderer>().material.mainTexture = Resources.Load("LWFSprites/Boss/BlankTextures/Glasses/GlassesLWF_sheet") as Texture2D;
			return;
		}
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Faces/Glasses/", glassesID, "/GlassesLWF_sheet")) as Texture2D;
		if (texture2D != null)
		{
			glassesLWFSprite.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public bool SetExpression(BossExpression iExpression, int iExpressionLevel)
	{
		if (currentExpression == iExpression)
		{
			return false;
		}
		currentExpression = iExpression;
		ExpressionAnimation expressionAniamtionFromExpression = GetExpressionAniamtionFromExpression(iExpression, isStart: true);
		PlayExpressionClipOnce(expressionAniamtionFromExpression);
		currentAnimation = expressionAniamtionFromExpression;
		LWFSprite lWFSprite = mouthLWFSprite;
		lWFSprite.animationCompleteDelegate = (LWFSprite.LWFAnimationCompleteDelegate)Delegate.Combine(lWFSprite.animationCompleteDelegate, new LWFSprite.LWFAnimationCompleteDelegate(PlayLoopExpressionAfterStart));
		return true;
	}

	public void PlayLoopExpressionAfterStart(int startFrame, int endFrame)
	{
		LWFSprite lWFSprite = mouthLWFSprite;
		lWFSprite.animationCompleteDelegate = (LWFSprite.LWFAnimationCompleteDelegate)Delegate.Remove(lWFSprite.animationCompleteDelegate, new LWFSprite.LWFAnimationCompleteDelegate(PlayLoopExpressionAfterStart));
		ExpressionAnimation expressionAniamtionFromExpression = GetExpressionAniamtionFromExpression(currentExpression, isStart: false);
		PlayExpressionClipLooped(expressionAniamtionFromExpression);
		currentAnimation = expressionAniamtionFromExpression;
	}

	private ExpressionAnimation GetExpressionAniamtionFromExpression(BossExpression expression, bool isStart)
	{
		int num = (int)expression;
		num *= 2;
		if (!isStart)
		{
			num++;
		}
		return (ExpressionAnimation)num;
	}

	private void PlayExpressionClipOnce(ExpressionAnimation anim)
	{
		LWFAnimationInfo lWFAnimationInfo = GetLWFAnimationInfo(anim);
		if (eyeBrowLWFSprite != null)
		{
			eyeBrowLWFSprite.PlayClipOnce(lWFAnimationInfo.startFrame, lWFAnimationInfo.frameCount);
		}
		if (eyeLWFSprite != null)
		{
			eyeLWFSprite.PlayClipOnce(lWFAnimationInfo.startFrame, lWFAnimationInfo.frameCount);
		}
		if (mouthLWFSprite != null)
		{
			mouthLWFSprite.PlayClipOnce(lWFAnimationInfo.startFrame, lWFAnimationInfo.frameCount);
		}
		if (noseLWFSprite != null)
		{
			noseLWFSprite.PlayClipOnce(lWFAnimationInfo.startFrame, lWFAnimationInfo.frameCount);
		}
	}

	private void PlayExpressionClipLooped(ExpressionAnimation anim)
	{
		LWFAnimationInfo lWFAnimationInfo = GetLWFAnimationInfo(anim);
		if (eyeBrowLWFSprite != null)
		{
			eyeBrowLWFSprite.PlayLoopedClip(lWFAnimationInfo.startFrame, lWFAnimationInfo.frameCount);
		}
		if (eyeLWFSprite != null)
		{
			eyeLWFSprite.PlayLoopedClip(lWFAnimationInfo.startFrame, lWFAnimationInfo.frameCount);
		}
		if (mouthLWFSprite != null)
		{
			mouthLWFSprite.PlayLoopedClip(lWFAnimationInfo.startFrame, lWFAnimationInfo.frameCount);
		}
		if (noseLWFSprite != null)
		{
			noseLWFSprite.PlayLoopedClip(lWFAnimationInfo.startFrame, lWFAnimationInfo.frameCount);
		}
	}

	private LWFAnimationInfo GetLWFAnimationInfo(ExpressionAnimation anim)
	{
		animations.TryGetValue(anim, out var value);
		return value;
	}

	public static void InitializeExpressionAnimationInfo()
	{
		animations = new Dictionary<ExpressionAnimation, LWFAnimationInfo>();
		TextAsset textAsset = (TextAsset)Resources.Load(expressionFlagsFile, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load Animation Flag File");
		}
		string text = textAsset.text;
		string[] array = text.Split('\n');
		foreach (string text2 in array)
		{
			if (text2.Trim() == string.Empty)
			{
				continue;
			}
			string[] array2 = GHTool.ParseRow(text2);
			string text3 = array2[0].Trim();
			object @enum = GetEnum(typeof(ExpressionAnimation), text3);
			if (@enum == null)
			{
				if (GameModel.isTestMode)
				{
					Debug.LogWarning(text3 + " is not found in CharacterAnimations");
				}
				continue;
			}
			ExpressionAnimation expressionAnimation = (ExpressionAnimation)@enum;
			int strt = Convert.ToInt32(array2[1]);
			int cnt = Convert.ToInt32(array2[2]);
			LWFAnimationInfo value = new LWFAnimationInfo(expressionAnimation, strt, cnt);
			ExpressionAnimation key = expressionAnimation;
			if (!animations.ContainsKey(key))
			{
				animations.Add(key, value);
			}
		}
		infoInitialized = true;
	}

	public static object GetEnum(Type enumType, string value1)
	{
		if (Enum.IsDefined(enumType, value1))
		{
			return Enum.Parse(enumType, value1);
		}
		return null;
	}
}
