using UnityEngine;

public class FlashbangWeaponScript : GrenadeWeaponScript
{
	public float[] DizzyChance = new float[2] { 0.2f, 0.4f };

	protected override void SendBossDamage(BodyPart iBodyPart)
	{
		SendBossDamage(iBodyPart, iCanSetExpression: true);
		if (Random.value <= DizzyChance[base.weaponLevelInInt])
		{
			PlayScene.instance.GetBoss().PlayDizzyAction();
		}
	}
}
