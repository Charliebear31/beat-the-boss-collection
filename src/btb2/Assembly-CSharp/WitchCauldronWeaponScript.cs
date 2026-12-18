using System;
using System.Collections;
using UnityEngine;

public class WitchCauldronWeaponScript : WeaponScript
{
	public AudioClip[] WitchSounds;

	protected float ZoffSet;

	protected BossScript bossScript;

	protected FixedJoint cauldronBossJoint;

	public float AddYToHead = 0.1f;

	protected bool isBossInCauldron;

	protected override void Start()
	{
		base.Start();
		isBossInCauldron = false;
		bossScript = PlayScene.instance.GetCurrentBoss();
		BossHandler.spawnBossDelegate = (BossHandler.SpawnBossDelegate)Delegate.Combine(BossHandler.spawnBossDelegate, new BossHandler.SpawnBossDelegate(SpawnBossHandler));
	}

	protected override void Update()
	{
		base.Update();
		if (isBossInCauldron)
		{
			if (cauldronBossJoint == null)
			{
				SetBossToNormal();
				isBossInCauldron = false;
				bossScript.SetCollidersTrigger(flag: false);
			}
			if ((PlayScene.instance.GetBoss().IsBossDead() || PlayScene.instance.GetBoss().isFruitNinjaKill) && cauldronBossJoint != null)
			{
				cauldronBossJoint.breakForce = 0f;
				SetBossToNormal();
				PlayScene.instance.GetBoss().PlayTwitchingAction();
			}
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		GameObject gameObject = iCollision.gameObject;
		base.OnCollisionEnter(iCollision);
		bool flag = false;
		ContactPoint[] contacts = iCollision.contacts;
		foreach (ContactPoint contactPoint in contacts)
		{
			if (contactPoint.thisCollider.name == "Tip")
			{
				flag = true;
			}
		}
		if (flag && !PlayScene.instance.GetBoss().IsBossDead() && cauldronBossJoint == null)
		{
			if (iCollision.gameObject.name == "head")
			{
				AttachBossToCauldron();
				GHTool.PlaySound(collideBossSounds, base.transform.position);
			}
			else
			{
				AttachToCauldronTorso();
			}
		}
	}

	protected void AttachToCauldronTorso()
	{
		bossScript.body.transform.localScale = new Vector3(0.8f, 0.4f, 0.2f);
		bossScript.leftHand.transform.localScale = new Vector3(0f, 0f, 0f);
		bossScript.rightHand.transform.localScale = new Vector3(0f, 0f, 0f);
		bossScript.leftFoot.transform.localScale = new Vector3(0f, 0f, 0f);
		bossScript.rightFoot.transform.localScale = new Vector3(0f, 0f, 0f);
		bossScript.head.collider.isTrigger = true;
		cauldronBossJoint = base.gameObject.AddComponent<FixedJoint>();
		cauldronBossJoint.connectedBody = bossScript.head.rigidbody;
		PlayScene.instance.GetBoss().PlayTwitchingAction();
		PlayScene.instance.GetBoss().changeBossColour(Color.red, 4f);
		StartCoroutine(DelayDestroyJointTorsoe(1f));
	}

	protected void AttachBossToCauldron()
	{
		bossScript.head.transform.localScale = new Vector3(0.7f, 0.8f, 0.9f);
		Vector3 position = bossScript.head.transform.position;
		bossScript.head.transform.position = new Vector3(theTransform.position.x, theTransform.position.y + 2f * AddYToHead, position.z);
		Quaternion identity = Quaternion.identity;
		identity.eulerAngles = new Vector3(0f, 0f, 180f);
		bossScript.head.transform.rotation = identity;
		bossScript.head.collider.isTrigger = true;
		cauldronBossJoint = base.gameObject.AddComponent<FixedJoint>();
		cauldronBossJoint.connectedBody = bossScript.head.rigidbody;
		PlayScene.instance.GetBoss().PlayOuchAction();
		PlayScene.instance.GetBoss().changeBossColour(Color.red, 4f);
		StartCoroutine(DelayDestroyJointHead(1f));
	}

	protected IEnumerator DelayDestroyJointTorsoe(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		cauldronBossJoint.breakForce = 20f;
		if (cauldronBossJoint != null)
		{
			isBossInCauldron = true;
		}
	}

	protected IEnumerator DelayDestroyJointHead(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		cauldronBossJoint.breakForce = 10f;
		if (cauldronBossJoint != null)
		{
			isBossInCauldron = true;
		}
	}

	private void SpawnBossHandler(BossID iBossID)
	{
		bossScript = PlayScene.instance.GetCurrentBoss();
	}

	protected void SetBossToNormal()
	{
		bossScript.head.transform.localScale = new Vector3(1f, 1f, 1f);
		bossScript.body.transform.localScale = new Vector3(1f, 1f, 1f);
		bossScript.leftFoot.transform.localScale = new Vector3(1f, 1f, 1f);
		bossScript.rightFoot.transform.localScale = new Vector3(1f, 1f, 1f);
		bossScript.leftHand.transform.localScale = new Vector3(1f, 1f, 1f);
		bossScript.rightHand.transform.localScale = new Vector3(1f, 1f, 1f);
		bossScript.SetCollidersTrigger(flag: false);
		PlayScene.instance.GetBoss().changeBossColour(Color.white, 4f);
	}

	public override void DestroyWeapon()
	{
		bossScript.SetCollidersTrigger(flag: false);
		SetBossToNormal();
		base.DestroyWeapon();
	}
}
