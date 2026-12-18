using System.Collections;
using UnityEngine;

public class GumBubbleScript : MonoBehaviour
{
	protected int gumCount;

	private int currentMaxGumCount;

	public BossController bossController;

	public float damage;

	public float coinsPerHit;

	private Vector3 currentPos;

	private float EAT_DUR = 0.1f;

	private float DESTROY_TIME_AFTER_POPPED = 6f;

	public int currentLevel { get; private set; }

	public bool canAddMoreGum { get; private set; }

	private void Start()
	{
		canAddMoreGum = true;
	}

	private void Update()
	{
	}

	public void SetCurrentLevel(int iCurrentLevel)
	{
		currentLevel = iCurrentLevel;
		currentMaxGumCount = GetCurrentMaxCount();
		currentPos = base.transform.localPosition;
		if (!GameController.instance.isSuperMode)
		{
		}
	}

	public int GetCurrentMaxCount()
	{
		int result = 0;
		if (currentLevel == 0)
		{
			result = 6;
		}
		else if (currentLevel == 1)
		{
			result = 8;
		}
		else if (currentLevel == 2)
		{
			result = 10;
		}
		return result;
	}

	public void AddGumCount()
	{
		gumCount++;
		canAddMoreGum = false;
		float num = 0f;
		if (gumCount == 1)
		{
			base.transform.localScale = new Vector3(1E-05f, 1E-05f, 1f);
		}
		if (gumCount < currentMaxGumCount)
		{
			bossController.PlayChewingAnimation();
			num = (float)gumCount * 0.13f;
			GHUtility.ScaleTo(base.gameObject, new Vector3(num, num, 1f), EAT_DUR);
			currentPos.y += 0.01f;
			GHUtility.MoveTo(base.gameObject, currentPos, EAT_DUR);
			GHUtility.PlaySound(Sound.soundGumEating);
			StartCoroutine(ResetCanAddMoreGum());
		}
		else if (gumCount == currentMaxGumCount)
		{
			GHUtility.PlaySound(Sound.soundGumEating);
			StartCoroutine(PopSoon());
		}
	}

	private IEnumerator PopSoon()
	{
		yield return new WaitForSeconds(2f);
		if (currentLevel == 0)
		{
			base.transform.localPosition = new Vector3(0f, -0.3f, -0.54f - base.transform.parent.position.z);
		}
		else if (currentLevel == 1)
		{
			base.transform.localPosition = new Vector3(0f, -0.2f, -0.54f - base.transform.parent.position.z);
		}
		else if (currentLevel == 2)
		{
			base.transform.localPosition = new Vector3(0f, -0.1f, -0.54f - base.transform.parent.position.z);
		}
		GHUtility.PlaySound(Sound.soundSlap1);
		tk2dSprite oneSprite = base.gameObject.GetComponent<tk2dSprite>();
		oneSprite.spriteId = oneSprite.GetSpriteIdByName("gumExploded");
		GetComponent<AutoDestroyObject>().ResetDestroyTimer(DESTROY_TIME_AFTER_POPPED);
		new MessageAttackBoss(bossController.head, damage, WeaponType.Gum, WoundType.Bruise, coinsPerHit, 0f);
		if (currentLevel == 2)
		{
			bossController.AttachBodyPartToWall(BodyPartType.Head, iAttach: true, iCanRotate: false);
			yield return new WaitForSeconds(DESTROY_TIME_AFTER_POPPED);
			bossController.AttachBodyPartToWall(BodyPartType.Head, iAttach: false, iCanRotate: false);
		}
	}

	private IEnumerator ResetCanAddMoreGum()
	{
		yield return new WaitForSeconds(EAT_DUR);
		canAddMoreGum = true;
	}
}
