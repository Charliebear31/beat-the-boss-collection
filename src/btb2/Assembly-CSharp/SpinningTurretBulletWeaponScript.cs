public class SpinningTurretBulletWeaponScript : GunWeaponScript
{
	public SpinningTurretWeaponScript parentScript;

	protected override void SendBossDamage(BodyPart iBodyPart, bool iCanSetExpression)
	{
		if (iBodyPart != null && iBodyPart.bossScript != null)
		{
			float num = damage[base.weaponLevelInInt];
			if (alternateImageIndex > -1 && alternateImageIndex < alternateImageCriticalMultiplier.Length && alternateImageCriticalMultiplier[alternateImageIndex] > 0f)
			{
				num *= alternateImageCriticalMultiplier[alternateImageIndex];
			}
			if (parentScript == null)
			{
				iBodyPart.bossScript.AttackBoss(num, coinsPerHit[base.weaponLevelInInt], woundID, weaponID, iBodyPart, iCanSetExpression);
				return;
			}
			float iDamageAmount = parentScript.getDamage();
			float coin = parentScript.getCoin();
			iBodyPart.bossScript.AttackBoss(iDamageAmount, coin, woundID, weaponID, iBodyPart, iCanSetExpression);
		}
	}
}
