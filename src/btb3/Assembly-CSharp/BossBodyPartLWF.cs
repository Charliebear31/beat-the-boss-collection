using UnityEngine;

public class BossBodyPartLWF : MonoBehaviour
{
	public LWFSprite bodyPartLWFSprite;

	public LWFSprite wound1LWFSprite;

	public LWFSprite wound2LWFSprite;

	public LWFSprite clothesLWFSprite;

	public GameObject body;

	public WoundScript wound1Script;

	public WoundScript wound2Script;

	protected bool useWound1 = true;

	protected ClothingID currentClothingID;

	protected BodyPartType bodyPartType;

	protected virtual void Start()
	{
		Vector3 zero = Vector3.zero;
		zero.z = bodyPartLWFSprite.transform.position.z;
		bodyPartLWFSprite.transform.position = body.transform.position + zero;
		wound1LWFSprite.transform.position = body.transform.position + zero;
		wound2LWFSprite.transform.position = body.transform.position + zero;
		clothesLWFSprite.transform.position = body.transform.position + zero;
		bodyPartLWFSprite.transform.localPosition = new Vector3(bodyPartLWFSprite.transform.localPosition.x, bodyPartLWFSprite.transform.localPosition.y, 0f);
		wound1LWFSprite.transform.localPosition = new Vector3(wound1LWFSprite.transform.localPosition.x, wound1LWFSprite.transform.localPosition.y, -0.0002f);
		wound2LWFSprite.transform.localPosition = new Vector3(wound2LWFSprite.transform.localPosition.x, wound2LWFSprite.transform.localPosition.y, -0.00015f);
		clothesLWFSprite.transform.localPosition = new Vector3(clothesLWFSprite.transform.localPosition.x, clothesLWFSprite.transform.localPosition.y, -0.0001f);
	}

	public void SetBase(BossBaseID baseID, BodyPartType bodyPart)
	{
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Bodies/", baseID, "/", baseID, "_", bodyPart, string.Empty)) as Texture2D;
		if (!(texture2D == null))
		{
			bodyPartLWFSprite.gameObject.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public void SetClothing(ClothingID clothingID, BodyPartType bodyPart)
	{
		currentClothingID = clothingID;
		bodyPartType = bodyPart;
		LoadClothing(clothingID, bodyPartType, 0);
	}

	public void UpdateWoundSequence(int level)
	{
		LoadClothing(currentClothingID, bodyPartType, level);
	}

	protected void LoadClothing(ClothingID clothingID, BodyPartType bodyPart, int level)
	{
		if (clothesLWFSprite.gameObject.GetComponent<Renderer>() == null)
		{
			return;
		}
		if (clothingID == ClothingID.None)
		{
			clothesLWFSprite.gameObject.GetComponent<Renderer>().material.mainTexture = Resources.Load(string.Concat("LWFSprites/Boss/BlankTextures/", bodyPart, "/", bodyPart, "LWF_sheet")) as Texture2D;
			return;
		}
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Clothes/", clothingID, "/", clothingID, "_", bodyPart, "_", level, string.Empty)) as Texture2D;
		if (!(texture2D == null))
		{
			clothesLWFSprite.gameObject.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public void SetBodyPartColour(Color color)
	{
		bodyPartLWFSprite.GetComponent<Renderer>().material.color = color;
	}

	public void SetWoundsColour(Color color)
	{
		wound1LWFSprite.GetComponent<Renderer>().material.color = color;
		wound2LWFSprite.GetComponent<Renderer>().material.color = color;
	}

	public virtual void SetClothesColour(Color color)
	{
		clothesLWFSprite.GetComponent<Renderer>().material.color = color;
	}

	public Color GetBodyPartColour()
	{
		return bodyPartLWFSprite.GetComponent<Renderer>().material.color;
	}

	public Color GetWoundsColour()
	{
		return wound1LWFSprite.GetComponent<Renderer>().material.color;
	}

	public Color GetClothesColour()
	{
		return clothesLWFSprite.GetComponent<Renderer>().material.color;
	}

	public void RemoveAllWounds()
	{
		wound1Script.RemoveWound();
		wound2Script.RemoveWound();
	}

	public void ApplyWound(WoundID iWoundID, float iDur)
	{
		int num = GetWoundLevelByType(iWoundID) + 1;
		if (num == 0)
		{
			WoundScript woundScript;
			if (useWound1)
			{
				woundScript = wound1Script;
				useWound1 = false;
			}
			else
			{
				woundScript = wound2Script;
				useWound1 = true;
			}
			woundScript.SetWoundImage(iWoundID, num, iDur);
		}
		else if (CheckIfWoundHasMoreLevel(iWoundID))
		{
			GetWoundScriptByType(iWoundID).SetWoundImage(iWoundID, num, iDur);
		}
		else
		{
			ResetWoundDestroyTimer(iWoundID);
		}
	}

	public WoundScript GetWoundScriptByType(WoundID iWoundID)
	{
		if (wound1Script.woundID == iWoundID)
		{
			return wound1Script;
		}
		if (wound2Script.woundID == iWoundID)
		{
			return wound2Script;
		}
		return null;
	}

	public int GetWoundLevelByType(WoundID iWoundID)
	{
		WoundScript woundScript;
		if (wound1Script.woundID == iWoundID)
		{
			woundScript = wound1Script;
		}
		else
		{
			if (wound2Script.woundID != iWoundID)
			{
				return -1;
			}
			woundScript = wound2Script;
		}
		int num = -1;
		return woundScript.woundLevel;
	}

	public bool CheckIfWoundHasMoreLevel(WoundID iWoundID)
	{
		WoundScript woundScript;
		if (wound1Script.woundID == iWoundID)
		{
			woundScript = wound1Script;
		}
		else
		{
			if (wound2Script.woundID != iWoundID)
			{
				return false;
			}
			woundScript = wound2Script;
		}
		bool flag = false;
		return woundScript.CheckIfWoundHasMoreLevel();
	}

	public void ResetWoundDestroyTimer(WoundID iWoundID)
	{
		WoundScript woundScript;
		if (wound1Script.woundID == iWoundID)
		{
			woundScript = wound1Script;
		}
		else
		{
			if (wound2Script.woundID != iWoundID)
			{
				return;
			}
			woundScript = wound2Script;
		}
		woundScript.ResetWoundDestroyTimer();
	}
}
