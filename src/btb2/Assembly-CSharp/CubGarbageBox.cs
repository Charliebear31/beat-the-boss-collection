using System.Collections;
using UnityEngine;

public class CubGarbageBox : MonoBehaviour
{
	public tk2dSprite[] boxSides = new tk2dSprite[6];

	private int[] garbageImagesID = new int[6];

	private tk2dSpriteCollectionData[] garbageCollectionID = new tk2dSpriteCollectionData[6];

	private bool isImagesSet;

	protected void Awake()
	{
	}

	protected void Start()
	{
		StartCoroutine(ApplyImagesEnum());
	}

	protected void Update()
	{
	}

	public void SetGarbageImages(int[] iImageID, tk2dSpriteCollectionData[] iCollectionID)
	{
		garbageImagesID = iImageID;
		garbageCollectionID = iCollectionID;
		isImagesSet = true;
	}

	protected IEnumerator ApplyImagesEnum()
	{
		yield return new WaitForSeconds(0.01f);
		if (!isImagesSet)
		{
			StartCoroutine(ApplyImagesEnum());
			yield break;
		}
		float max = 0.15f;
		for (int i = 0; i < boxSides.Length; i++)
		{
			if (i <= garbageImagesID.Length && i <= garbageCollectionID.Length && garbageCollectionID[i] != null && garbageImagesID[i] != 0)
			{
				boxSides[i].SetSprite(garbageCollectionID[i], garbageImagesID[i]);
			}
			float x = boxSides[i].GetBounds().size.x;
			float y = boxSides[i].GetBounds().size.y;
			float scale = 1f;
			if (x > y)
			{
				if (x > max)
				{
					scale = max / x;
				}
			}
			else if (y > max)
			{
				scale = max / y;
			}
			Vector3 vScale = new Vector3(scale, scale, scale);
			boxSides[i].scale = vScale;
			Quaternion locRot = boxSides[i].transform.localRotation;
			Vector3 locVecRot = locRot.eulerAngles;
			locVecRot.z = 45f;
			locRot.eulerAngles = locVecRot;
			boxSides[i].transform.localRotation = locRot;
		}
	}
}
