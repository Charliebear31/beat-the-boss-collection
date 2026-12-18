using UnityEngine;

public class StampedeWeaponScript : WeaponScript
{
	private BossScript boss;

	private bool moveRight = true;

	public float moveSpeed = 2f;

	private Vector3 moveSpeedVec = default(Vector3);

	private Vector3 shakeAmount = new Vector3(1f, 1f, 0f);

	protected override void Start()
	{
		base.Start();
		base.transform.localEulerAngles = default(Vector3);
		base.transform.position = new Vector3(PlayScene.instance.mainCamera.transform.position.x - 3f, -0.55f, -1.5f);
		if (Random.value > 0.5f)
		{
			moveRight = false;
			base.transform.position = new Vector3(PlayScene.instance.mainCamera.transform.position.x + 3f, -0.55f, -1.5f);
			GetComponent<tk2dSprite>().FlipX = true;
		}
		moveSpeedVec = new Vector3(moveSpeed, 0f, 0f);
		PlayScene.instance.mainCameraScript.shakeCamera(0.115f, 0.0005f);
	}

	protected override void Update()
	{
		base.Update();
		base.transform.position = base.transform.position + ((!moveRight) ? (-moveSpeedVec) : moveSpeedVec) * Time.deltaTime + Vector3.up * 0.007f * Mathf.Sin(base.transform.position.x * 10f);
		if (moveRight && base.transform.position.x > PlayScene.instance.mainCamera.transform.position.x + 2.9f)
		{
			DestroyWeapon();
		}
		else if (!moveRight && base.transform.position.x < PlayScene.instance.mainCamera.transform.position.x - 2.9f)
		{
			DestroyWeapon();
		}
	}

	private void OnTriggerEnter(Collider iCollision)
	{
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		GameObject gameObject = null;
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			gameObject = GetExplosionPrefabOnBoss();
			GHTool.PlaySound(collideBossSounds, iCollision.transform.position);
			SendBossDamage(iCollision);
			boss.FlattenBoss(1f);
		}
	}
}
