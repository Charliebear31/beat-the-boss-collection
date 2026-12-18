using System;
using UnityEngine;

public class SpinningTurretWeaponManager : WeaponManager
{
	public float[] damagePerSecond = new float[2] { 13f, 13f };

	public float[] maxDamagePerHit = new float[2] { 13f, 13f };

	public float[] coinsPerSecond = new float[2] { 5f, 7f };

	public float[] maxCoinsPerHit = new float[2] { 10f, 15f };

	protected float currentDamage;

	protected float currentCoin;

	protected override void Update()
	{
		base.Update();
		if (PlayScene.instance.GetCurrentBoss().IsBossDead())
		{
			currentCoin = 0f;
			currentDamage = 0f;
		}
		else
		{
			currentDamage += damagePerSecond[GetWeaponLevel()] * Time.deltaTime;
			currentCoin += coinsPerSecond[GetWeaponLevel()] * Time.deltaTime;
		}
	}

	public float getDamage()
	{
		if (currentDamage >= maxDamagePerHit[GetWeaponLevel()])
		{
			currentDamage -= maxDamagePerHit[GetWeaponLevel()];
			return maxDamagePerHit[GetWeaponLevel()];
		}
		float result = ((!(currentDamage < 1f)) ? currentDamage : 1f);
		currentDamage = 0f;
		return result;
	}

	public float getCoin()
	{
		if (currentCoin >= maxCoinsPerHit[GetWeaponLevel()])
		{
			currentCoin -= maxCoinsPerHit[GetWeaponLevel()];
			return maxCoinsPerHit[GetWeaponLevel()];
		}
		float result = currentCoin;
		currentCoin = 0f;
		return result;
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		bool flag = false;
		if (currentWeaponCount < maximumCount[num] || maximumCount[num] < 0 || !maxCountPreventsCreation)
		{
			flag = true;
		}
		if (flag && maximumCount[num] > 0 && currentWeaponCount >= maximumCount[num] && !maxCountPreventsCreation && weaponPrefab.GetComponent<WeaponScript>() != null)
		{
			WeaponManagerHandler.RemoveWeaponGO(weaponID, weaponPrefab.GetComponent<WeaponScript>().destroyTime);
		}
		if (flag)
		{
			GameObject gameObject = null;
			gameObject = ((!registerWeapon) ? (UnityEngine.Object.Instantiate(weaponPrefab) as GameObject) : WeaponManagerHandler.InstantiateWeapon(weaponPrefab));
			if (gameObject != null)
			{
				weaponScript = gameObject.GetComponent<WeaponScript>();
				WeaponScript weaponScript2 = weaponScript;
				weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				weaponScript.InitWeaponScript(iTouchedGO, iEndedPos, (WeaponLevel)GetWeaponLevel());
				LaunchWeapon(weaponScript, iEndedPos - iBeganPos, iLaunchForce, tapToAutoAim);
				gameObject.GetComponent<SpinningTurretWeaponScript>().manager = this;
			}
		}
		return weaponScript;
	}
}
