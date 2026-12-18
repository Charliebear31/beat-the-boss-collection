using System.Collections;
using UnityEngine;

public class WoundScript : MonoBehaviour
{
	public float woundLastTime = 5f;

	public float fadeOutTime = 0.5f;

	public int woundLevel;

	public BodyPartType bodyPart;

	public WoundType woundType;

	protected virtual void Start()
	{
	}

	protected virtual void Update()
	{
	}

	private IEnumerator DestoryWound(float iDur)
	{
		yield return new WaitForSeconds(iDur);
		GameController.instance.ghTool.FadeTo(base.gameObject, 0f, fadeOutTime);
		yield return new WaitForSeconds(fadeOutTime + 0.5f);
		Object.Destroy(base.gameObject);
	}

	public IEnumerator DestroyWoundNow(float iFadeTime)
	{
		GameController.instance.ghTool.FadeTo(base.gameObject, 0f, iFadeTime);
		yield return new WaitForSeconds(iFadeTime + 0.5f);
		Object.Destroy(base.gameObject);
	}

	public virtual void SetWoundImage(WoundType iWoundType, int iWoundLevel, float iDur)
	{
		woundType = iWoundType;
		woundLevel = iWoundLevel;
		tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
		int spriteIdByName = component.GetSpriteIdByName("Wound_" + woundType.ToString() + "_" + bodyPart.ToString() + "_" + woundLevel);
		if (spriteIdByName != 0)
		{
			component.spriteId = spriteIdByName;
		}
		else
		{
			MonoBehaviour.print("wound sprite not found!Wound_" + woundType.ToString() + "_" + bodyPart.ToString() + "_" + woundLevel);
		}
		SetWoundDestroyTime(iDur);
	}

	public virtual void SetWoundImage(WoundType iWoundType, int iWoundLevel)
	{
		SetWoundImage(iWoundType, iWoundLevel, -1f);
	}

	public virtual void ResetWoundDestroyTimer()
	{
		StopAllCoroutines();
		StartCoroutine(DestoryWound(woundLastTime));
	}

	public virtual bool CheckIfWoundHasMoreLevel()
	{
		bool result = false;
		tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
		if (component.GetSpriteIdByName("Wound_" + woundType.ToString() + "_" + bodyPart.ToString() + "_" + (woundLevel + 1)) != 0)
		{
			result = true;
		}
		return result;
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
