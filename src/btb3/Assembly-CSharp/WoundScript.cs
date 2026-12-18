using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WoundScript : MonoBehaviour
{
	public struct WoundTextureKey
	{
		public int level;

		public BodyPartType bodyPart;

		public WoundID woundID;

		public WoundTextureKey(int level, BodyPartType bodyPart, WoundID woundID)
		{
			this.level = level;
			this.bodyPart = bodyPart;
			this.woundID = woundID;
		}
	}

	public static Dictionary<WoundTextureKey, Texture2D> woundTextures;

	public static bool dictionaryInitialized;

	public float woundLastTime = 5f;

	public float fadeOutTime = 0.5f;

	public int woundLevel;

	public BodyPartType bodyPart;

	public WoundID woundID;

	protected virtual void Start()
	{
		if (!dictionaryInitialized)
		{
			woundTextures = new Dictionary<WoundTextureKey, Texture2D>();
			dictionaryInitialized = true;
		}
	}

	protected virtual void Update()
	{
	}

	private IEnumerator DestroyWound(float iDur)
	{
		yield return new WaitForSeconds(iDur);
		GHTool.FadeTo(base.gameObject, 0f, fadeOutTime);
		yield return new WaitForSeconds(fadeOutTime + 0.5f);
		RemoveWound();
	}

	public IEnumerator DestroyWoundNow(float iFadeTime)
	{
		GHTool.FadeTo(base.gameObject, 0f, iFadeTime);
		yield return new WaitForSeconds(iFadeTime + 0.5f);
		RemoveWound();
	}

	public virtual void SetWoundImage(WoundID iWoundID, int iWoundLevel, float iDur)
	{
		woundID = iWoundID;
		woundLevel = iWoundLevel;
		WoundTextureKey key = new WoundTextureKey(iWoundLevel, bodyPart, iWoundID);
		if (woundTextures.ContainsKey(key))
		{
			woundTextures.TryGetValue(key, out var value);
			base.gameObject.GetComponent<Renderer>().material.SetTexture("_MainTex", value);
			base.gameObject.GetComponent<Renderer>().material.color = Color.white;
		}
		else
		{
			Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Wounds/", iWoundID, "/", iWoundID, "_", bodyPart, "_", iWoundLevel, string.Empty)) as Texture2D;
			if (texture2D == null)
			{
				return;
			}
			base.gameObject.GetComponent<Renderer>().material.SetTexture("_MainTex", texture2D);
			base.gameObject.GetComponent<Renderer>().material.color = Color.white;
			woundTextures.Add(key, texture2D);
		}
		SetWoundDestroyTime(iDur);
	}

	public virtual void SetWoundImage(WoundID iWoundID, int iWoundLevel)
	{
		SetWoundImage(iWoundID, iWoundLevel, -1f);
	}

	public virtual void ResetWoundDestroyTimer()
	{
		StopAllCoroutines();
		StartCoroutine(DestroyWound(woundLastTime));
	}

	public virtual bool CheckIfWoundHasMoreLevel()
	{
		WoundTextureKey key = new WoundTextureKey(woundLevel + 1, bodyPart, woundID);
		if (woundTextures.ContainsKey(key))
		{
			return true;
		}
		Object @object = Resources.Load(string.Concat("LWFSprites/Boss/Wounds/", woundID, "/", woundID, "_", bodyPart, "_", woundLevel, string.Empty));
		if (@object == null)
		{
			return false;
		}
		return true;
	}

	public virtual void SetWoundDestroyTime(float iDur)
	{
		StopAllCoroutines();
		if (iDur > 0f)
		{
			woundLastTime = iDur;
		}
		StartCoroutine(DestroyWound(woundLastTime));
	}

	public void RemoveWound()
	{
		base.gameObject.GetComponent<Renderer>().material.color = Vector4.zero;
		woundID = WoundID.None;
		woundLevel = -1;
	}
}
