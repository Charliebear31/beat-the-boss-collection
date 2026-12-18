using System.Collections;
using UnityEngine;

public class BossWizardScript : BossScript
{
	private int deathCount;

	private bool isDoingRage;

	public GameObject ragePrefab;

	private GameObject rageGO;

	public override void KillBoss(bool iPrintWeaponBalanceStatsIfTestMode)
	{
		if (isDoingRage)
		{
			StopRage();
		}
		else
		{
			deathCount++;
		}
		base.KillBoss(iPrintWeaponBalanceStatsIfTestMode);
	}

	public override void WakeUpBoss(bool iIsRevived)
	{
		base.WakeUpBoss(iIsRevived);
		if (deathCount > Random.Range(2, 6))
		{
			deathCount = 0;
			DoRageMode();
		}
	}

	private void DoRageMode()
	{
		if (PlayScene.instance.GetCurrentStageID() != StageID.Hallway)
		{
			SetBossExpression(BossExpression.Rage);
			isDoingRage = true;
			rageGO = Object.Instantiate(ragePrefab) as GameObject;
		}
	}

	private void StopRage()
	{
		isDoingRage = false;
		if (rageGO != null)
		{
			StartCoroutine(FadeRageGo(rageGO));
		}
	}

	private IEnumerator FadeRageGo(GameObject rageGO)
	{
		ParticleSystem ps = rageGO.GetComponentInChildren<ParticleSystem>();
		ps.Stop();
		tk2dSprite rageSprite = rageGO.GetComponent<tk2dSprite>();
		float timer = 40f / 51f;
		while (ps != null && ps.IsAlive() && rageSprite != null)
		{
			timer -= Time.deltaTime;
			rageSprite.color = new Color(0f, 0f, 0f, timer);
			yield return null;
		}
		if (rageGO != null)
		{
			Object.Destroy(rageGO);
		}
	}

	public override void SetBossExpression(BossExpression iExpression, bool iForceExpressionChange, float iResumeOriginalTime)
	{
		if (!isDoingRage)
		{
			base.SetBossExpression(iExpression, iForceExpressionChange, iResumeOriginalTime);
		}
	}

	protected override void OnDestroy()
	{
		if (rageGO != null)
		{
			Object.Destroy(rageGO);
		}
		base.OnDestroy();
	}
}
