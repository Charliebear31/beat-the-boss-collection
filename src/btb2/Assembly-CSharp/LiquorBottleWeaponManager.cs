using System.Collections;
using UnityEngine;

public class LiquorBottleWeaponManager : MultiPrefabWeaponManager
{
	public static int hitCount;

	protected int count;

	protected int rndMax;

	protected BossScript bossScript;

	protected override void Start()
	{
		base.Start();
		hitCount = 0;
		count = 0;
		bossScript = PlayScene.instance.GetCurrentBoss();
		rndMax = (int)(Random.value * 5f) + 5;
	}

	protected override void Update()
	{
		base.Update();
		if (hitCount > count)
		{
			if (count > 0)
			{
				StopCoroutine("DelayResetCount");
			}
			StartCoroutine("DelayResetCount", 5f);
			count++;
			if (count == rndMax - 3)
			{
				bossScript.PlayDizzyAction();
				MonoBehaviour.print("middle :" + count);
			}
			if (count > rndMax)
			{
				bossScript.PlayPukingAction();
				hitCount = 0;
				count = 0;
				rndMax = (int)(Random.value * 5f) + 5;
				MonoBehaviour.print("final :" + count);
			}
		}
	}

	private IEnumerator DelayResetCount(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		hitCount = 0;
		count = 0;
	}
}
