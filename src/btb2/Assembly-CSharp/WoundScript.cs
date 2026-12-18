using System.Collections;
using UnityEngine;

public class WoundScript : MonoBehaviour
{
	public float woundLastTime = 5f;

	public float fadeOutTime = 0.5f;

	public int woundLevel;

	public BodyPartType bodyPart;

	public WoundID woundID;

	public tk2dSprite woundSprite;

	protected virtual void Start()
	{
	}

	protected virtual void Update()
	{
	}

	private IEnumerator DestoryWound(float iDur)
	{
		yield return new WaitForSeconds(iDur);
		GHTool.FadeTo(base.gameObject, 0f, fadeOutTime);
		yield return new WaitForSeconds(fadeOutTime + 0.5f);
		Object.Destroy(base.gameObject);
	}

	public IEnumerator DestroyWoundNow(float iFadeTime)
	{
		GHTool.FadeTo(base.gameObject, 0f, iFadeTime);
		yield return new WaitForSeconds(iFadeTime + 0.5f);
		Object.Destroy(base.gameObject);
	}

	public virtual void SetWoundImage(WoundID iWoundID, int iWoundLevel, float iDur)
	{
		woundID = iWoundID;
		woundLevel = iWoundLevel;
		tk2dSprite tk2dSprite2 = GetWoundSprite();
		int spriteIdByName = tk2dSprite2.GetSpriteIdByName("Wound_" + woundID.ToString() + "_" + bodyPart.ToString() + "_" + woundLevel);
		if (spriteIdByName != 0)
		{
			tk2dSprite2.spriteId = spriteIdByName;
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
		StartCoroutine(DestoryWound(woundLastTime));
	}

	public virtual bool CheckIfWoundHasMoreLevel()
	{
		bool result = false;
		tk2dSprite tk2dSprite2 = GetWoundSprite();
		if (tk2dSprite2.GetSpriteIdByName("Wound_" + woundID.ToString() + "_" + bodyPart.ToString() + "_" + (woundLevel + 1)) != 0)
		{
			result = true;
		}
		return result;
	}

	private tk2dSprite GetWoundSprite()
	{
		if (woundSprite == null)
		{
			return base.gameObject.GetComponent<tk2dSprite>();
		}
		return woundSprite;
	}

	public virtual void SetWoundDestroyTime(float iDur)
	{
		StopAllCoroutines();
		if (iDur > 0f)
		{
			woundLastTime = iDur;
		}
		StartCoroutine(DestoryWound(woundLastTime));
	}
}
