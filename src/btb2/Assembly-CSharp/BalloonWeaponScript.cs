using System;
using System.Collections;
using UnityEngine;

public class BalloonWeaponScript : WeaponScript
{
	public GameObject balloon;

	public GameObject stringPrefab;

	public GameObject bossJoint;

	public float autoPopTime = 20f;

	protected BossScript boss;

	protected float balloonForce;

	protected float balloonForceWhenNotAttached = 600f;

	protected float balloonForceWhenAttached = 2400f;

	protected ConfigurableJoint configJoint;

	protected bool limbSevered;

	private bool destroyDelegateAlreadyCalled;

	private float chanceToSeverLimbOnKill = 0.4f;

	private float chanceToSeverLimbOnAttach = 0.08f;

	private float timeToReattachLimb = 10f;

	private bool ReattachWhenDestroyed;

	protected static int[] balloonsOnBodyParts = new int[6];

	private Collider contactedCollider;

	protected override void Start()
	{
		base.Start();
		balloonForce = balloonForceWhenNotAttached;
		if (balloon != null)
		{
			balloon.GetComponent<WeaponScript>().InitWeaponScript(base.transform.position, base.weaponLevelInInt);
		}
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (!boss.IsBossDead())
		{
			Collider[] array = Physics.OverlapSphere(base.transform.position, 1f);
			BodyPart bodyPart = boss.body;
			float num = 1000f;
			Collider[] array2 = array;
			foreach (Collider collider in array2)
			{
				if ((bool)collider && collider.gameObject.tag == GHConst.TAG_BODY_PART && (base.transform.position - collider.transform.position).sqrMagnitude < num)
				{
					num = (base.transform.position - collider.transform.position).sqrMagnitude;
					bodyPart = collider.GetComponent<BodyPart>();
				}
			}
			if (bodyPart == null)
			{
				return;
			}
			if ((base.transform.position - bodyPart.transform.position).sqrMagnitude < 1f && stringPrefab != null)
			{
				Quaternion identity = Quaternion.identity;
				if (boss != null)
				{
					identity = Quaternion.LookRotation(bodyPart.transform.position - base.transform.localPosition, new Vector3(0f, 0f, 1f));
					identity.x = 0f;
					identity.y = 0f;
					base.transform.rotation = identity;
				}
			}
		}
		Collider[] array3 = Physics.OverlapSphere(new Vector3(bossJoint.transform.position.x, bossJoint.transform.position.y, boss.body.transform.position.z), 0.05f);
		bool flag = false;
		contactedCollider = null;
		Collider[] array4 = array3;
		foreach (Collider collider2 in array4)
		{
			if ((bool)collider2 && collider2.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				flag = true;
				contactedCollider = collider2;
				break;
			}
		}
		if (flag && !boss.IsBossDead())
		{
			if (contactedCollider.gameObject.name == "head")
			{
				MonoBehaviour.print("HEAD");
				balloonsOnBodyParts[0]++;
			}
			else if (contactedCollider.gameObject.name == "rightHand")
			{
				MonoBehaviour.print("RIGHT HAND");
				balloonsOnBodyParts[1]++;
			}
			else if (contactedCollider.gameObject.name == "rightFoot")
			{
				MonoBehaviour.print("RIGHT FOOT");
				balloonsOnBodyParts[2]++;
			}
			else if (contactedCollider.gameObject.name == "leftHand")
			{
				MonoBehaviour.print("LEFT HAND");
				balloonsOnBodyParts[3]++;
			}
			else if (contactedCollider.gameObject.name == "leftFoot")
			{
				MonoBehaviour.print("LEFT FOOT");
				balloonsOnBodyParts[4]++;
			}
			else if (contactedCollider.gameObject.name == "body")
			{
				MonoBehaviour.print("BODY");
				balloonsOnBodyParts[5]++;
			}
			bool flag2 = true;
			for (int k = 0; k < balloonsOnBodyParts.Length; k++)
			{
				if (balloonsOnBodyParts[k] <= 0)
				{
					flag2 = false;
					break;
				}
			}
			if (flag2 && GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective69).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective69);
			}
			configJoint = bossJoint.AddComponent<ConfigurableJoint>();
			configJoint.xMotion = ConfigurableJointMotion.Locked;
			configJoint.yMotion = ConfigurableJointMotion.Locked;
			configJoint.zMotion = ConfigurableJointMotion.Locked;
			configJoint.angularXMotion = ConfigurableJointMotion.Locked;
			configJoint.angularYMotion = ConfigurableJointMotion.Locked;
			configJoint.angularZMotion = ConfigurableJointMotion.Free;
			configJoint.connectedBody = contactedCollider.rigidbody;
			balloonForce = balloonForceWhenAttached;
			base.transform.position = new Vector3(base.transform.position.x, base.transform.position.y, -0.48f);
			if (GameModel.IsRatedR() && UnityEngine.Random.value < chanceToSeverLimbOnAttach && !boss.IsLimbSevered(contactedCollider.GetComponent<BodyPart>().bodyPartType))
			{
				ReattachWhenDestroyed = true;
				SeverAttachedLimb();
				StartCoroutine(TimedReattachLimb());
			}
		}
		else
		{
			DetachBalloon();
		}
		StartCoroutine(AutoPopBalloon());
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
	}

	protected override void Update()
	{
		base.Update();
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (balloon != null)
		{
			balloon.rigidbody.AddForce(Vector3.up * balloonForce * Time.deltaTime, ForceMode.Acceleration);
		}
		if (configJoint != null && configJoint.connectedBody == null)
		{
			DetachBalloon();
		}
	}

	public void DetachBalloon()
	{
		balloon.collider.isTrigger = true;
		isDestroied = true;
		if (destroyWeaponDelegate != null)
		{
			destroyDelegateAlreadyCalled = true;
			destroyWeaponDelegate(this);
		}
		if (configJoint != null)
		{
			UnityEngine.Object.Destroy(configJoint);
		}
		balloon.rigidbody.velocity = Vector3.zero;
		balloonForce = balloonForceWhenNotAttached;
	}

	protected override void OnDestroy()
	{
		if (ReattachWhenDestroyed && configJoint != null && configJoint.connectedBody != null)
		{
			boss.AttachBossLimbs(configJoint.connectedBody.GetComponent<BodyPart>());
		}
		if (contactedCollider != null)
		{
			if (contactedCollider.gameObject.name == "head")
			{
				MonoBehaviour.print("Destroy HEAD");
				balloonsOnBodyParts[0]--;
			}
			else if (contactedCollider.gameObject.name == "rightHand")
			{
				MonoBehaviour.print("Destroy RIGHT HAND");
				balloonsOnBodyParts[1]--;
			}
			else if (contactedCollider.gameObject.name == "rightFoot")
			{
				MonoBehaviour.print("Destroy RIGHT FOOT");
				balloonsOnBodyParts[2]--;
			}
			else if (contactedCollider.gameObject.name == "leftHand")
			{
				MonoBehaviour.print("Destroy LEFT HAND");
				balloonsOnBodyParts[3]--;
			}
			else if (contactedCollider.gameObject.name == "leftFoot")
			{
				MonoBehaviour.print("Destroy LEFT FOOT");
				balloonsOnBodyParts[4]--;
			}
			else if (contactedCollider.gameObject.name == "body")
			{
				MonoBehaviour.print("Destroy BODY");
				balloonsOnBodyParts[5]--;
			}
		}
		if (!destroyDelegateAlreadyCalled && destroyWeaponDelegate != null)
		{
			destroyWeaponDelegate(this);
		}
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Remove(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
	}

	protected IEnumerator AutoPopBalloon()
	{
		yield return new WaitForSeconds(autoPopTime * UnityEngine.Random.Range(0.8f, 1.2f));
		if (balloon != null)
		{
			balloon.GetComponent<WeaponScript>().DoExplosion(balloon.transform.position);
		}
	}

	protected IEnumerator TimedReattachLimb()
	{
		yield return new WaitForSeconds(timeToReattachLimb);
		if (configJoint != null && configJoint.connectedBody != null)
		{
			boss.AttachBossLimbs(configJoint.connectedBody.GetComponent<BodyPart>());
		}
	}

	private void SeverAttachedLimb()
	{
		if (GameModel.IsRatedR() && !(configJoint == null) && !(configJoint.connectedBody == null))
		{
			BodyPart component = configJoint.connectedBody.GetComponent<BodyPart>();
			if (!limbSevered && component != null && component.bodyPartType != BodyPartType.Body)
			{
				limbSevered = true;
				boss.SeverBossLimb(component.bodyPartType, doEvenIfDead: true);
			}
		}
	}

	protected void bossDeathHandler(bool iIsDramaticKill, BossID iBossID, WeaponID iWeaponID, BodyPart iBodyPart)
	{
		if (GameModel.IsRatedR() && UnityEngine.Random.value < chanceToSeverLimbOnKill)
		{
			SeverAttachedLimb();
		}
	}
}
