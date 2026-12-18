using System.Collections;
using UnityEngine;

public class CoinScript : MonoBehaviour
{
	protected float touchCircleBigger = 1f;

	protected bool collecting;

	public float coinAmount = 1f;

	protected static float FLY_TIME = 0.5f;

	protected Sound dingSound = Sound.soundImpact14;

	private void Start()
	{
	}

	private void Update()
	{
		CheckForTouches();
	}

	protected virtual void CheckForTouches()
	{
		if (collecting || GameController.instance.IsMenuOpen())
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
				vector = GameController.instance.ghTool.GetWorldPos(touch.position);
			}
		}
		if (Input.GetMouseButtonDown(0))
		{
			flag = true;
			vector = GameController.instance.ghTool.GetWorldPos(Input.mousePosition);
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
		GHUtility.PlaySound(dingSound);
		StartCoroutine("CollectSoon");
	}

	protected virtual IEnumerator CollectSoon()
	{
		yield return new WaitForSeconds(Random.value * 0.5f);
		GHUtility.MoveTo(base.gameObject, new Vector3(2.9f, 2.3f, 0f), FLY_TIME);
		GameController.instance.ghTool.FadeTo(base.gameObject, 0f, FLY_TIME);
		base.rigidbody.isKinematic = true;
		StartCoroutine("DestroySoon");
	}

	protected virtual IEnumerator DestroySoon()
	{
		yield return new WaitForSeconds(FLY_TIME);
		new MessageAddCash(coinAmount);
		GHUtility.PlaySound(dingSound);
		Object.Destroy(base.gameObject);
	}

	public void Selected()
	{
		Debug.Log("Selected", this);
	}
}
