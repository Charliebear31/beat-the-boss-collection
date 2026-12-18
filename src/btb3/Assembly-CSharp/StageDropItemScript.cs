using System.Collections;
using UnityEngine;

public class StageDropItemScript : MonoBehaviour
{
	public float collectRadius = 0.45f;

	public AudioClip collectSound;

	public RewardType iRewardType;

	public float autoCollectTimer = 30f;

	public bool disableAutoCollect = true;

	public float amount = 1f;

	protected bool isCollecting;

	protected static float FLY_TIME = 0.5f;

	protected virtual void Start()
	{
		StartCoroutine(StartAutoCollectSoon(autoCollectTimer));
	}

	public virtual void CollectNow()
	{
		CollectItem();
	}

	public virtual void TouchBegan(Vector3 iTouchPos)
	{
		float sqrMagnitude = (base.transform.position - iTouchPos).sqrMagnitude;
		if (sqrMagnitude < collectRadius)
		{
			CollectItem();
		}
	}

	protected IEnumerator StartAutoCollectSoon(float iDur)
	{
		yield return new WaitForSeconds(iDur);
		if (disableAutoCollect)
		{
			Object.Destroy(base.gameObject);
		}
		else
		{
			CollectItem();
		}
	}

	protected virtual void CollectItem()
	{
		if (!isCollecting)
		{
			isCollecting = true;
			if (iRewardType == RewardType.Coins || iRewardType == RewardType.Diamonds || iRewardType == RewardType.Heart || iRewardType == RewardType.Xp || iRewardType == RewardType.WeaponPart)
			{
				StartCoroutine(CollectSoon());
			}
		}
	}

	protected virtual IEnumerator CollectSoon()
	{
		yield return new WaitForSeconds(Random.value * 0.5f);
		if (GetComponent<Collider>() != null)
		{
			Object.Destroy(GetComponent<Collider>());
		}
		Vector3 newPos = HUD.instance.GetMenuCoinPositionInPlayScene();
		newPos.z = -0.54f;
		GHTool.MoveTo(base.gameObject, newPos, FLY_TIME);
		GHTool.FadeTo(base.gameObject, 0f, FLY_TIME);
		GetComponent<Rigidbody>().isKinematic = true;
		StartCoroutine(DestroyAndRewardSoon());
	}

	protected virtual IEnumerator DestroyAndRewardSoon()
	{
		yield return new WaitForSeconds(FLY_TIME);
		if (iRewardType == RewardType.Coins)
		{
			GameModel.instance.AddCoins(amount, IncomeType.None);
		}
		else if (iRewardType == RewardType.Diamonds)
		{
			GameModel.instance.AddDiamonds(amount, IncomeType.None);
		}
		else if (iRewardType == RewardType.Heart)
		{
			GameModel.instance.AddHearts((int)amount, IncomeType.None);
		}
		else if (iRewardType == RewardType.Xp)
		{
			GameModel.instance.AddXP(amount);
		}
		SoundManager.instance.PlaySound(collectSound);
		Object.Destroy(base.gameObject);
	}

	public void Selected()
	{
		Debug.Log("Selected", this);
	}
}
