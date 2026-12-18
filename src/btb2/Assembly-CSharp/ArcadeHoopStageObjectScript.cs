using System;
using System.Collections;
using UnityEngine;

public class ArcadeHoopStageObjectScript : StageObjectScript
{
	public float timeNeededToTrap = 3f;

	public GameObject hoopFront;

	protected float timer;

	protected bool isBossTouchingHoop;

	protected bool isBossInHoop;

	protected float orgHeadMass;

	protected bool bossIsDead;

	protected FixedJoint swingBossJoint;

	protected override void Start()
	{
		base.Start();
		swingBossJoint = base.gameObject.AddComponent<FixedJoint>();
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
		BossScript.bossWokeUpDelegate = (BossScript.BossWokeUpDelegate)Delegate.Combine(BossScript.bossWokeUpDelegate, new BossScript.BossWokeUpDelegate(bossWokeUpHandler));
	}

	protected override void Update()
	{
		base.Update();
		if (timer > 0f)
		{
			timer -= Time.deltaTime;
		}
		else if (isBossTouchingHoop && !bossIsDead && swingBossJoint != null)
		{
			AttachBossToHoop();
		}
		else if (isBossInHoop && swingBossJoint != null && swingBossJoint.connectedBody == null)
		{
			DetachBossFromHoop();
		}
	}

	protected void bossDeathHandler(bool iIsDramaticKill, BossID iBossID, WeaponID iWeaponID, BodyPart iBodyPart)
	{
		bossIsDead = true;
		if (isBossInHoop)
		{
			DetachBossFromHoop();
		}
	}

	protected void bossWokeUpHandler(BossID iBossID)
	{
		bossIsDead = false;
	}

	protected virtual void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.gameObject.name == "head")
		{
			timer = timeNeededToTrap;
			isBossTouchingHoop = true;
		}
	}

	protected virtual void OnTriggerExit(Collider iCollider)
	{
		if (iCollider.gameObject.name == "head")
		{
			isBossTouchingHoop = false;
		}
	}

	public virtual void AttachBossToHoop()
	{
		orgHeadMass = PlayScene.instance.GetBossHeadTransform().rigidbody.mass;
		isBossTouchingHoop = false;
		isBossInHoop = true;
		if (hoopFront != null && hoopFront.GetComponent<tk2dSprite>() != null)
		{
			hoopFront.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
		}
		BossScript boss = PlayScene.instance.GetBoss();
		boss.head.transform.position = new Vector3(base.transform.position.x, base.transform.position.y + 0.12f, boss.head.transform.position.z);
		boss.head.transform.rotation = Quaternion.identity;
		if (boss.head.GetComponent<DraggableObject>() != null)
		{
			boss.head.GetComponent<DraggableObject>().isDraggable = false;
		}
		boss.head.rigidbody.mass = 100f;
		if (swingBossJoint != null)
		{
			swingBossJoint.connectedBody = boss.head.rigidbody;
		}
		boss.PlaySurpriseAction();
		StartCoroutine(makeBossAngry());
	}

	public virtual void DetachBossFromHoop()
	{
		isBossInHoop = false;
		BossScript boss = PlayScene.instance.GetBoss();
		boss.head.rigidbody.mass = orgHeadMass;
		if (boss.head.GetComponent<DraggableObject>() != null)
		{
			boss.head.GetComponent<DraggableObject>().isDraggable = true;
		}
		if (hoopFront != null && hoopFront.GetComponent<tk2dSprite>() != null)
		{
			hoopFront.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
		}
		if (swingBossJoint != null)
		{
			swingBossJoint.connectedBody = null;
		}
	}

	public virtual bool checkBossInHoop()
	{
		return isBossInHoop;
	}

	protected void OnDestroy()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Remove(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
		BossScript.bossWokeUpDelegate = (BossScript.BossWokeUpDelegate)Delegate.Remove(BossScript.bossWokeUpDelegate, new BossScript.BossWokeUpDelegate(bossWokeUpHandler));
	}

	protected IEnumerator makeBossAngry()
	{
		yield return new WaitForSeconds(10f);
		while (isBossInHoop)
		{
			PlayScene.instance.GetBoss().PlayBossCryAction();
			yield return new WaitForSeconds(10f);
		}
	}
}
