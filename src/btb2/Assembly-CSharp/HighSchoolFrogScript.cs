using System;
using System.Collections;
using UnityEngine;

public class HighSchoolFrogScript : WeaponScript
{
	public AudioClip soundFrogHit;

	public string stuckWallImageName;

	public string stuckFloorImageName;

	protected bool stuck;

	private float floorY;

	private float creationTime;

	protected static int frogCount;

	protected override void Start()
	{
		base.Start();
		creationTime = Time.time;
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
		stuck = false;
		frogCount++;
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective50).objectiveState == ObjectiveState.Showing && frogCount >= 20)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective50);
		}
		float num = UnityEngine.Random.value + 0.2f;
		StartCoroutine("DelayHitTheWall", num);
		if (GameModel.IsHudIPad())
		{
			floorY = -1.15f;
		}
		else
		{
			floorY = -0.85f;
		}
	}

	protected override void Update()
	{
		base.Update();
		if (!stuck && base.transform.position.y < floorY)
		{
			SetUpTheStuckFrog(stuckFloorImageName);
		}
		else if (!stuck && base.transform.position.x > 1f)
		{
			SetUpTheStuckFrog(stuckWallImageName);
		}
	}

	protected IEnumerator DelayHitTheWall(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		if (!stuck)
		{
			if (base.transform.position.y < -1.08f)
			{
				SetUpTheStuckFrog(stuckFloorImageName);
			}
			else
			{
				SetUpTheStuckFrog(stuckWallImageName);
			}
		}
	}

	protected void SetUpTheStuckFrog(string imageName)
	{
		GHTool.PlaySound(soundFrogHit, base.transform.position);
		stuck = true;
		base.rigidbody.isKinematic = true;
		GHTool.SwitchImageTo(base.gameObject, imageName);
		Vector3 position = base.transform.position;
		if (imageName == stuckFloorImageName)
		{
			Quaternion identity = Quaternion.identity;
			base.transform.rotation = identity;
			position.z += 0.2f;
		}
		else
		{
			position.z += 0.44f;
		}
		base.transform.position = position;
	}

	protected void OnTriggerEnter(Collider iCollider)
	{
		if (stuck || !(iCollider.gameObject.name == "head"))
		{
			return;
		}
		stuck = true;
		StopCoroutine("DelayHitTheWall");
		DraggableObject component = base.gameObject.GetComponent<DraggableObject>();
		if (component != null)
		{
			UnityEngine.Object.DestroyObject(component);
			UnityEngine.Object.Destroy(base.rigidbody);
		}
		GHTool.PlaySound(soundFrogHit, base.transform.position);
		Vector3 position = iCollider.gameObject.transform.position;
		position.x += UnityEngine.Random.Range(-0.15f, 0.15f);
		position.y += UnityEngine.Random.Range(-0.15f, 0.15f);
		position.z = base.transform.position.z;
		if (!PlayScene.instance.GetBoss().IsBossDead() && UnityEngine.Random.value > 0.6f)
		{
			if ((double)UnityEngine.Random.value < 0.9)
			{
				PlayScene.instance.GetBoss().SetBossExpressionWithSound(BossExpression.Surprised, BossSound.Ah);
			}
			else
			{
				GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
				PlayScene.instance.GetBoss().PlayChewingAction(3);
				StartCoroutine(TauntAfterEat());
			}
		}
		base.transform.position = position;
		SendBossDamage(iCollider);
		base.transform.parent = iCollider.gameObject.transform;
	}

	protected IEnumerator TauntAfterEat()
	{
		yield return new WaitForSeconds(1.5f);
		PlayScene.instance.GetBoss().SetBossExpressionWithSound(BossExpression.Taunt, BossSound.Fart1);
	}

	public override void DestroyWeapon()
	{
		base.DestroyWeapon();
		frogCount--;
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Remove(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
	}

	private void bossDeathHandler(bool iIsDramaticKill, BossID iBossID, WeaponID iWeaponID, BodyPart iBodyPart)
	{
		MonoBehaviour.print(Time.time - creationTime);
		if (Time.time - creationTime < 0.3f && GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective51).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective51);
		}
	}
}
