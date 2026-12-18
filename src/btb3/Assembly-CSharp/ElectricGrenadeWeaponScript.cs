using System.Collections;
using UnityEngine;

public class ElectricGrenadeWeaponScript : GrenadeWeaponScript
{
	public float[] electrifiedTime = new float[2] { 0.5f, 0.8f };

	protected override void Start()
	{
		base.Start();
		StartCoroutine(BlinkGrenade());
	}

	private IEnumerator BlinkGrenade()
	{
		tk2dSprite sprite = GetComponent<tk2dSprite>();
		while (true)
		{
			sprite.SetSprite("ElectricGrenadeOn");
			yield return new WaitForSeconds(0.3f);
			sprite.SetSprite("ElectricGrenadeOff");
			yield return new WaitForSeconds(0.3f);
		}
	}

	public override void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if ((bool)collider)
			{
				TeslaCoilWeaponScript component = collider.gameObject.GetComponent<TeslaCoilWeaponScript>();
				if (component != null && component.weaponID == WeaponID.TeslaCoil)
				{
					component.Overload();
				}
			}
		}
		base.DoExplosionWithDamage(iRadius, iPower, iUpwardMult, iPosition);
	}

	protected override void SendBossDamage(BodyPart iBodyPart)
	{
		PlayScene.instance.GetBoss().PlayElectrifiedAction(electrifiedTime[base.weaponLevelInInt]);
		base.SendBossDamage(iBodyPart);
	}
}
