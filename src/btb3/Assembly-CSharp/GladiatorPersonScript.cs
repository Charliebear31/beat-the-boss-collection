using System.Collections;
using UnityEngine;

public class GladiatorPersonScript : MonoBehaviour
{
	public bool isEmperor;

	public float animateTime = 0.3f;

	public float animateDistance = 0.1f;

	public float cheerTime = 0.5f;

	public string imageName = "GladiatorCrowd1";

	public string restingName = "Normal";

	public string upvoteName = "Cheer";

	public string downvoteName = "Angry";

	protected tk2dSprite oneSprite;

	protected int restingImageID;

	protected int upvoteImageID;

	protected int downvoteImageID;

	protected virtual void Start()
	{
		StartCoroutine(PlayAnimation());
		GetSprites();
		if (restingImageID != 0 && oneSprite != null)
		{
			oneSprite.spriteId = restingImageID;
		}
	}

	protected virtual void GetSprites()
	{
		oneSprite = base.gameObject.GetComponent<tk2dSprite>();
		int num = 0;
		if (oneSprite != null && restingName.Trim() != string.Empty)
		{
			num = oneSprite.GetSpriteIdByName(imageName + restingName);
			if (num > 0)
			{
				restingImageID = num;
			}
		}
		num = 0;
		if (oneSprite != null && upvoteName.Trim() != string.Empty)
		{
			num = oneSprite.GetSpriteIdByName(imageName + upvoteName);
			if (num > 0)
			{
				upvoteImageID = num;
			}
		}
		num = 0;
		if (oneSprite != null && downvoteName.Trim() != string.Empty)
		{
			num = oneSprite.GetSpriteIdByName(imageName + downvoteName);
			if (num > 0)
			{
				downvoteImageID = num;
			}
		}
	}

	protected virtual IEnumerator PlayAnimation()
	{
		yield return new WaitForSeconds(Random.value * animateTime * 6f);
		while (true)
		{
			GHTool.MoveBy(base.gameObject, new Vector3(0f, animateDistance, 0f), animateTime);
			yield return new WaitForSeconds(animateTime + 3f * animateTime * Random.value);
			GHTool.MoveBy(base.gameObject, new Vector3(0f, 0f - animateDistance, 0f), animateTime);
			yield return new WaitForSeconds(animateTime + 3f * animateTime * Random.value);
		}
	}

	public virtual IEnumerator Upvote()
	{
		yield return new WaitForSeconds(Random.value * animateTime);
		if (oneSprite != null && restingImageID != 0 && upvoteImageID != 0)
		{
			oneSprite.spriteId = upvoteImageID;
			yield return new WaitForSeconds(cheerTime * 4f);
			oneSprite.spriteId = restingImageID;
		}
	}

	public virtual IEnumerator Downvote()
	{
		yield return new WaitForSeconds(Random.value * animateTime);
		if (oneSprite != null && restingImageID != 0 && downvoteImageID != 0)
		{
			oneSprite.spriteId = downvoteImageID;
			yield return new WaitForSeconds(cheerTime * 4f);
			oneSprite.spriteId = restingImageID;
		}
	}
}
