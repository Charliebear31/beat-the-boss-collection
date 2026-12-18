using UnityEngine;

public class BBGunWeaponScript : GunWeaponScript
{
	public float[] bonusChance = new float[2];

	public float[] bonusMultiplier = new float[2] { 5f, 5f };

	public GameObject bonusEffect;

	public AudioClip bonusSound;

	public float bonusDestroyPSTime = 1f;

	protected GameObject bonusPS;

	protected override void Start()
	{
		base.Start();
		if (bonusChance[base.weaponLevelInInt] - Random.Range(0f, 1f) >= 0f)
		{
			Color color = new Color(Random.Range(0f, 1f), Random.Range(0f, 1f), Random.Range(0f, 1f), 1f);
			if (GetComponent<tk2dSprite>() != null)
			{
				GetComponent<tk2dSprite>().color = color;
			}
			if (bonusEffect != null)
			{
				bonusPS = PlayScene.instance.InstantiateManagedGO(bonusEffect, base.transform.position, Quaternion.identity);
			}
			if (bonusPS != null)
			{
				bonusPS.transform.parent = base.transform;
				bonusPS.AddComponent<destroyThisTimed>().destroyTime = bonusDestroyPSTime;
			}
			if (bonusSound != null)
			{
				GHTool.PlaySound(bonusSound, base.transform.position);
			}
			coinsPerHit[base.weaponLevelInInt] = coinsPerHit[base.weaponLevelInInt] * bonusMultiplier[base.weaponLevelInInt];
		}
	}

	protected override void Update()
	{
		base.Update();
		if (bonusPS != null)
		{
			bonusPS.transform.rotation = Quaternion.identity;
		}
	}
}
