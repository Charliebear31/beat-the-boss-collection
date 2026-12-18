using System.Collections;
using UnityEngine;

public class NemeanCestusWeaponManager : WeaponManager
{
	private ArrayList comboTracker;

	public float comboResetTime = 1.5f;

	private float comboResetTimer;

	private bool[] level0Combo0 = new bool[4] { true, false, true, false };

	private bool[] level0Combo1 = new bool[4] { false, true, false, true };

	private bool[] level1Combo0 = new bool[4] { true, true, false, false };

	private bool[] level1Combo1 = new bool[4] { false, false, true, true };

	private bool[] level2Combo0 = new bool[8] { true, true, true, true, true, true, true, true };

	private bool[] level2Combo1 = new bool[8];

	protected override void Start()
	{
		base.Start();
		comboTracker = new ArrayList();
	}

	protected override void Update()
	{
		base.Update();
		comboResetTimer -= Time.deltaTime;
		if (comboResetTimer <= 0f)
		{
			comboTracker.Clear();
		}
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		if (checkForCombo())
		{
			(iWeaponScript as NemeanCestusWeaponScript).doPunch(this, isSpecial: true);
			comboTracker.Clear();
			coolDownTimer *= 2f;
		}
		else
		{
			(iWeaponScript as NemeanCestusWeaponScript).doPunch(this, isSpecial: false);
		}
	}

	public void ReportHit(bool isOnRight)
	{
		comboTracker.Insert(0, isOnRight);
		comboResetTimer = comboResetTime;
	}

	private bool checkForCombo()
	{
		if (comboTracker.Count < 4)
		{
			return false;
		}
		if (PlayScene.instance.GetCurrentBoss().IsBossDead())
		{
			comboTracker.Clear();
			return false;
		}
		bool flag = comboTracker.Count >= level0Combo0.Length;
		bool flag2 = comboTracker.Count >= level0Combo1.Length;
		bool flag3 = comboTracker.Count >= level1Combo0.Length;
		bool flag4 = comboTracker.Count >= level1Combo1.Length;
		bool flag5 = comboTracker.Count >= level2Combo0.Length && GetWeaponLevel() > 0;
		bool flag6 = comboTracker.Count >= level2Combo1.Length && GetWeaponLevel() > 0;
		if (flag)
		{
			for (int i = 0; i < level0Combo0.Length; i++)
			{
				if (!flag)
				{
					break;
				}
				if ((bool)comboTracker[i] != level0Combo0[i])
				{
					flag = false;
				}
			}
		}
		if (flag2)
		{
			for (int j = 0; j < level0Combo1.Length; j++)
			{
				if (!flag2)
				{
					break;
				}
				if ((bool)comboTracker[j] != level0Combo1[j])
				{
					flag2 = false;
				}
			}
		}
		if (flag3)
		{
			for (int k = 0; k < level1Combo0.Length; k++)
			{
				if (!flag3)
				{
					break;
				}
				if ((bool)comboTracker[k] != level1Combo0[k])
				{
					flag3 = false;
				}
			}
		}
		if (flag4)
		{
			for (int l = 0; l < level1Combo1.Length; l++)
			{
				if (!flag4)
				{
					break;
				}
				if ((bool)comboTracker[l] != level1Combo1[l])
				{
					flag4 = false;
				}
			}
		}
		if (flag5)
		{
			for (int m = 0; m < level2Combo0.Length; m++)
			{
				if (!flag5)
				{
					break;
				}
				if ((bool)comboTracker[m] != level2Combo0[m])
				{
					flag5 = false;
				}
			}
		}
		if (flag6)
		{
			for (int n = 0; n < level2Combo1.Length; n++)
			{
				if (!flag6)
				{
					break;
				}
				if ((bool)comboTracker[n] != level2Combo1[n])
				{
					flag6 = false;
				}
			}
		}
		return flag || flag2 || flag3 || flag4 || flag5 || flag6;
	}
}
