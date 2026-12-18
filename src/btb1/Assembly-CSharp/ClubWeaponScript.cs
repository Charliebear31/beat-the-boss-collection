using UnityEngine;

public class ClubWeaponScript : MeleeWeaponScript
{
	public float ballTime = 4f;

	public float ballPercentage = 0.3f;

	private float ballCoolDownTimer;

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
		if (ballCoolDownTimer >= 0f)
		{
			ballCoolDownTimer -= Time.deltaTime;
			return;
		}
		ballCoolDownTimer = ballTime;
		float value = Random.value;
		if (dragger.isBeingDragged && ballPercentage < value)
		{
			new MessageCreateWeapon(WeaponType.ClubBall, 1, new Vector3(0f, 0f, base.gameObject.transform.position.z), subType);
		}
	}
}
