using System.Collections;
using UnityEngine;

public class DefibWeaponScript : WeaponScript
{
	public float[] speed;

	public GameObject leftPad;

	public GameObject rightPad;

	public float finalScale;

	public float finalXPos;

	public bool ScreenShake = true;

	private BossScript boss;

	private bool movingTowardBoss;

	private bool canHit;

	protected override void Start()
	{
		base.Start();
		base.transform.rotation = Quaternion.identity;
		movingTowardBoss = false;
		canHit = false;
		boss = PlayScene.instance.GetCurrentBoss();
		StartCoroutine(Scale());
		movingTowardBoss = true;
	}

	protected override void Update()
	{
		base.Update();
		if (movingTowardBoss)
		{
			if (!boss)
			{
				boss = PlayScene.instance.GetCurrentBoss();
			}
			Vector3 position = base.gameObject.transform.position;
			Vector3 position2 = boss.bodyTransform.position;
			position2.z = position.z;
			base.gameObject.transform.position = Vector3.Lerp(position, position2, 1f - speed[base.weaponLevelInInt] + 0.25f);
		}
	}

	private IEnumerator Scale()
	{
		Vector3 moveTo = Vector3.right * finalXPos;
		moveTo.z = rightPad.transform.position.z;
		GHTool.MoveTo(rightPad, moveTo, speed[base.weaponLevelInInt]);
		moveTo = Vector3.right * (0f - finalXPos);
		moveTo.z = leftPad.transform.position.z;
		GHTool.MoveTo(leftPad, moveTo, speed[base.weaponLevelInInt]);
		GHTool.ScaleTo(rightPad, Vector3.one * finalScale, speed[base.weaponLevelInInt]);
		GHTool.ScaleTo(leftPad, Vector3.one * finalScale, speed[base.weaponLevelInInt]);
		yield return new WaitForSeconds(speed[base.weaponLevelInInt]);
		canHit = true;
	}

	private void OnTriggerStay(Collider iCollider)
	{
		if (canHit && (bool)boss && !boss.IsBossDead())
		{
			SendBossDamage(iCollider);
			canHit = false;
			boss.PlayTwitchingAction();
			boss.PlayElectrifiedAction(1.5f);
			SoundManager.instance.PlaySound(collideBossSounds);
			boss.PlayJumpAction(Random.value > 0.5f);
		}
	}
}
