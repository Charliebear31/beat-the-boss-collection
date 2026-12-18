using System.Collections;
using UnityEngine;

public class CoinScript : MonoBehaviour
{
	protected float touchCircleBigger = 0.45f;

	protected bool collecting;

	public float coinAmount = 1f;

	public bool isDiamond;

	public AudioClip collectSound;

	protected static float FLY_TIME = 0.5f;

	private void Start()
	{
	}

	private void Update()
	{
		CheckForTouches();
	}

	protected virtual void CheckForTouches()
	{
		if (collecting || HUD.IsMenuOpen())
		{
			return;
		}
		bool flag = false;
		Vector3 vector = Vector3.zero;
		for (int i = 0; i < Input.touches.Length; i++)
		{
			Touch touch = Input.GetTouch(i);
			if (touch.phase == TouchPhase.Began)
			{
				flag = true;
				vector = GHTool.GetWorldPos(touch.position);
			}
		}
		if (Input.GetMouseButtonDown(0))
		{
			flag = true;
			vector = GHTool.GetWorldPos(Input.mousePosition);
		}
		if (flag)
		{
			float sqrMagnitude = (base.transform.position - vector).sqrMagnitude;
			if (sqrMagnitude < touchCircleBigger)
			{
				CollectCoin();
			}
		}
	}

	protected virtual void CollectCoin()
	{
		collecting = true;
		GHTool.PlaySound(collectSound, 0.5f);
		StartCoroutine("CollectSoon");
	}

	protected virtual IEnumerator CollectSoon()
	{
		yield return new WaitForSeconds(Random.value * 0.5f);
		if (base.collider != null)
		{
			Object.Destroy(base.collider);
		}
		Vector3 newPos = GameModel.instance.GetMenuCoinPositionInPlayScene();
		newPos.z = -0.54f;
		GHTool.MoveTo(base.gameObject, newPos, FLY_TIME);
		GHTool.FadeTo(base.gameObject, 0f, FLY_TIME);
		base.rigidbody.isKinematic = true;
		StartCoroutine("DestroySoon");
	}

	protected virtual IEnumerator DestroySoon()
	{
		yield return new WaitForSeconds(FLY_TIME);
		if (isDiamond)
		{
			GameModel.instance.AddDiamonds(coinAmount, IncomeType.None);
		}
		else
		{
			GameModel.instance.AddCoins(coinAmount, IncomeType.None);
		}
		GHTool.PlaySound(collectSound, 0.5f);
		Object.Destroy(base.gameObject);
	}

	public void Selected()
	{
		Debug.Log("Selected", this);
	}
}
