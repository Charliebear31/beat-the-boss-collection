public class MessageAttackBoss : Message
{
	public BodyPart bodyPart { get; private set; }

	public float damgeAmount { get; private set; }

	public WeaponType weaponType { get; private set; }

	public WoundType woundType { get; private set; }

	public float coinPerHit { get; private set; }

	public float criticalMultiplier { get; private set; }

	public MessageAttackBoss(BodyPart _bodyPart, float _damgeAmount, WeaponType _weaponType, WoundType _woundType, float _coinPerHit, float _criticalMultiplier = 0f)
	{
		bodyPart = _bodyPart;
		damgeAmount = _damgeAmount;
		weaponType = _weaponType;
		woundType = _woundType;
		coinPerHit = _coinPerHit;
		criticalMultiplier = _criticalMultiplier;
		register("MSG_ATTACK_BOSS");
	}
}
