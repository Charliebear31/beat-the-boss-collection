using System;
using UnityEngine;

public class BlizzardWeaponManager : MonoBehaviour
{
	public ParticleSystem BlizzardPS;

	public float BlizzardIntensity = 300f;

	public GameObject[] FlyingObjectPrefabs;

	public int MaxAmountPerPrefab = 5;

	public float CreateFlyingObjectChance = 0.5f;

	private float BLIZZARD_ON_TIME = 4f;

	private float blizzardOnTimer;

	private bool blizzardOn;

	protected void Start()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
		blizzardOnTimer = BLIZZARD_ON_TIME;
		blizzardOn = true;
	}

	protected void Update()
	{
		if (blizzardOnTimer > 0f)
		{
			blizzardOnTimer -= Time.deltaTime;
			return;
		}
		blizzardOn = false;
		BlizzardPS.emissionRate = 0f;
	}

	protected void BossDeathHandler(bool iIsDramaticKill, WeaponID iWeaponID, BodyPart iBodyPart, bool iHadCrown)
	{
		float value = UnityEngine.Random.value;
		if (value < 1f)
		{
			BlizzardPS.emissionRate = BlizzardIntensity;
			blizzardOnTimer = UnityEngine.Random.Range(BLIZZARD_ON_TIME, BLIZZARD_ON_TIME + 3f);
		}
	}

	protected void OnDestroy()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Remove(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
	}
}
