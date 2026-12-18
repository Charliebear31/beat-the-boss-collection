using System.Collections;
using UnityEngine;

public class SharkWeaponScript : PassThroughWeaponScript
{
	private bool hasHitBoss;

	public Vector3 initialPosition = Vector3.left;

	public Vector3 offsetPosition = Vector3.zero;

	public Vector3[] driveToPosition;

	public float driveTime = 2f;

	public float turnTime = 2f;

	public bool directionFlag;

	protected double updateTime = 0.2;

	protected double timestamp;

	public double minAttackDistance = 1.1;

	public GameObject sharkPrefab;

	public bool isActive = true;

	public bool canLaunchShark = true;

	public float launchForwardForce;

	public float launchForce;

	public GameObject waterWavePS;

	public AudioClip sharkEmergeSound;

	public float[] sharkSevereLimbChance = new float[2] { 0.1f, 0.1f };

	protected override void Update()
	{
		base.Update();
		if (!isActive || !canLaunchShark || !((double)Time.fixedTime - timestamp > updateTime))
		{
			return;
		}
		timestamp = Time.time;
		BossScript boss = PlayScene.instance.GetBoss();
		bool flag = false;
		if (GHTool.CheckMinRange(base.gameObject, boss.head.gameObject, minAttackDistance))
		{
			if (Random.Range(0, 10) > 3)
			{
				SharkAttack();
			}
			else
			{
				canLaunchShark = false;
			}
		}
	}

	public override void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
	{
		base.weaponLevelInInt = iWeaponLevel;
		switchDirection();
		if (Random.value > 0.5f)
		{
			switchDirection();
		}
	}

	public void SharkAttack()
	{
		Vector3 position = base.gameObject.transform.position;
		position.z -= 0.4f;
		GameObject gameObject = Object.Instantiate(sharkPrefab) as GameObject;
		gameObject.GetComponent<SharkAttackWeaponScript>().severeLimbChance = sharkSevereLimbChance[base.weaponLevelInInt];
		if (directionFlag)
		{
			gameObject.gameObject.GetComponent<Rigidbody>().AddForce(launchForwardForce, 0f, 0f);
			gameObject.gameObject.GetComponent<Rigidbody>().AddForce(0f, launchForce, 0f);
		}
		else
		{
			gameObject.gameObject.GetComponent<Rigidbody>().AddForce(0f - launchForwardForce, 0f, 0f);
			gameObject.gameObject.GetComponent<Rigidbody>().AddForce(0f, launchForce, 0f);
		}
		gameObject.transform.position = position;
		isActive = false;
		tk2dSprite component = GetComponent<tk2dSprite>();
		int spriteIdByName = component.GetSpriteIdByName("_DefaultNone");
		component.spriteId = spriteIdByName;
		GHTool.PlaySound(sharkEmergeSound);
		DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.gameObject.transform.position);
		base.DestroyWeapon();
	}

	public void moveIntoPosition()
	{
		float num = 0f;
		offsetPosition = PlayScene.instance.mainCamera.transform.position + initialPosition;
		if (GameModel.IsHudIPad())
		{
			GameObject bottomWall = PlayScene.instance.GetCurrentStage().bottomWall;
			num = bottomWall.transform.position.y + bottomWall.GetComponent<BoxCollider>().size.y / 2f;
			offsetPosition.y = num;
		}
		base.transform.position = offsetPosition;
		for (int i = 0; i < driveToPosition.Length; i++)
		{
			driveToPosition[i].x += PlayScene.instance.mainCamera.transform.position.x;
			driveToPosition[i].y = offsetPosition.y;
		}
		StartCoroutine(driveIntoPosition());
	}

	public override void OnTriggerEnter(Collider iCollider)
	{
	}

	protected virtual void switchDirection()
	{
		directionFlag = !directionFlag;
		Vector3 localScale = base.gameObject.transform.localScale;
		localScale.x *= -1f;
		base.gameObject.transform.localScale = localScale;
		localScale = GetComponent<SphereCollider>().center;
		localScale.x *= -1f;
		GetComponent<SphereCollider>().center = localScale;
		initialPosition.x *= -1f;
		for (int i = 0; i < driveToPosition.Length; i++)
		{
			driveToPosition[i].x *= -1f;
		}
	}

	protected IEnumerator driveIntoPosition()
	{
		for (int i = 0; i < driveToPosition.Length; i++)
		{
			GHTool.MoveTo(base.gameObject, driveToPosition[i], driveTime);
			yield return new WaitForSeconds(driveTime - 0.3f);
			directionFlag = !directionFlag;
			Vector3 flipScale = base.gameObject.transform.localScale;
			flipScale.x *= -1f;
			if (flipScale.x > 0f)
			{
				flipScale.x += 0.3f;
			}
			else
			{
				flipScale.x -= 0.3f;
			}
			GHTool.ScaleTo(base.gameObject, flipScale, turnTime, EZAnimation.EASING_TYPE.Default);
			yield return new WaitForSeconds(turnTime - 0.3f);
		}
		base.DestroyWeapon();
	}
}
