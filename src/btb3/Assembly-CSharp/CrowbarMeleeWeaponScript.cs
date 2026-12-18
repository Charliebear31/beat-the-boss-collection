using UnityEngine;

public class CrowbarMeleeWeaponScript : SwordActionMeleeWeaponScript
{
	protected float vibrateDelay;

	protected float vibrateNum;

	protected int turn = 1;

	protected float minVelocityToVibrate = 50f;

	protected float timesToVibrate = 10f;

	public float[] vibrateForce = new float[2] { 2000f, 2000f };

	protected float timeBetweenVibration = 0.02f;

	private BossScript boss;

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
		if (vibrateDelay > 0f)
		{
			vibrateDelay -= Time.deltaTime;
		}
		if (!(boss == null) && vibrateNum > 0f && vibrateDelay <= 0f)
		{
			boss.head.GetComponent<Rigidbody>().AddRelativeForce(vibrateForce[base.weaponLevelInInt] * (vibrateNum / timesToVibrate) * (float)turn, 0f, 0f);
			boss.body.GetComponent<Rigidbody>().AddRelativeForce(vibrateForce[base.weaponLevelInInt] * (vibrateNum / timesToVibrate) * (float)turn, 0f, 0f);
			vibrateNum -= 1f;
			vibrateDelay = timeBetweenVibration;
			turn *= -1;
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		boss = PlayScene.instance.GetBoss();
		float sqrMagnitude = base.gameObject.GetComponent<Rigidbody>().velocity.sqrMagnitude;
		if (sqrMagnitude >= minVelocityToVibrate && boss != null && iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			vibrateNum = timesToVibrate;
			if (Random.value > 0.7f)
			{
				BossScript bossScript = PlayScene.instance.GetBoss();
				bossScript.PlayHypnotisedAction(1f);
			}
		}
	}

	protected override void OnDragBegin()
	{
		IsBeingDragged = true;
		GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)120;
		GHTool.RotateTo(base.gameObject, new Vector3(0f, 0f, 90f), 0.5f);
	}
}
