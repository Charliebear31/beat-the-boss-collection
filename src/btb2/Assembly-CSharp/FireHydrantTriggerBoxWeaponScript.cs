using System.Collections;
using UnityEngine;

public class FireHydrantTriggerBoxWeaponScript : PassThroughWeaponScript
{
	private FixedJoint theJoint;

	private int HitCount;

	public int maxHitCount = 10;

	public float hitDiminishRate = 0.5f;

	public float holdBossTime = 3f;

	public int growSize = 7;

	public float bossSizeGrowRate = 0.05f;

	public float bossSizeShrinkRate = 0.05f;

	public bool canAttack;

	public GameObject rocketEmmiterPS;

	public AudioClip launchBossSound;

	protected override void Start()
	{
		base.Start();
		StartCoroutine(HitDiminish());
	}

	public override void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && canAttack)
		{
			SendBossDamage(iCollider);
			canAttack = false;
			StartCoroutine(DelayNextAttack());
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
		}
	}

	protected IEnumerator DelayNextAttack()
	{
		yield return new WaitForSeconds(0.5f);
		canAttack = true;
	}

	public override void OnTriggerStay(Collider iCollider)
	{
		if (!activateTriggerStay || !(iCollider.gameObject.tag == GHConst.TAG_BODY_PART) || hasCollidedBoss)
		{
			return;
		}
		hasCollidedBoss = true;
		SendBossDamage(iCollider);
		StartCoroutine(RunHitCoolDownTimer());
		DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
		GHTool.PlaySound(collideBossSounds, base.transform.position);
		HitCount++;
		if (HitCount > maxHitCount && theJoint == null)
		{
			BossScript bossScript = iCollider.gameObject.GetComponent<BodyPart>().bossScript;
			if (!bossScript.IsBossDead() && !bossScript.isBossDrasticEffect)
			{
				bossScript.isBossDrasticEffect = true;
				bossScript.MakeBossFat(growSize, bossSizeGrowRate, holdBossTime, bossSizeShrinkRate);
				bossScript.changeEntireBossColour(new Color(0.3f, 0.8f, 1f, 1f), 3f, dontHealColourUntilNextDeath: true, autoHealColor: true, 7f);
				AttachBoss(bossScript.body.gameObject);
			}
		}
	}

	public void AttachBoss(GameObject bossGO)
	{
		if (theJoint == null)
		{
			Vector3 position = base.gameObject.transform.position;
			position.z = bossGO.transform.position.z;
			bossGO.transform.position = position;
			Quaternion rotation = bossGO.transform.rotation;
			rotation.z = 0f;
			bossGO.transform.rotation = rotation;
			theJoint = base.gameObject.AddComponent<FixedJoint>();
			theJoint.breakForce = 3500f;
			theJoint.connectedBody = bossGO.gameObject.rigidbody;
			StartCoroutine(BreakHold());
		}
	}

	public void DettachBoss()
	{
		FixedJoint fixedJoint = theJoint;
		if (fixedJoint != null)
		{
			fixedJoint.connectedBody = null;
			theJoint = null;
			Object.DestroyObject(fixedJoint);
		}
	}

	public void AttachRocketToBoss()
	{
		BossScript boss = PlayScene.instance.GetBoss();
		boss.SetCollidersTrigger(flag: true);
		GameObject gameObject = boss.head.gameObject;
		GameObject gameObject2 = Object.Instantiate(rocketEmmiterPS) as GameObject;
		Vector3 position = gameObject.transform.position;
		position.z = -0.2f;
		gameObject2.gameObject.transform.position = position;
		Quaternion rotation = gameObject.transform.rotation;
		gameObject2.gameObject.transform.rotation = rotation;
		FixedJoint fixedJoint = gameObject2.AddComponent<FixedJoint>();
		fixedJoint.connectedBody = gameObject.gameObject.rigidbody;
		fixedJoint.breakForce = 13500f;
		Vector3[] path = iTweenPath.GetPath("FireHydrantFlyPath1");
		for (int i = 0; i < path.Length; i++)
		{
			path[i] += gameObject.transform.position;
		}
		float num = 3f;
		iTween.MoveTo(gameObject2, iTween.Hash("path", path, "easetype", iTween.EaseType.linear, "time", num));
		gameObject2.gameObject.GetComponent<FireHydrantRocketScript>().StartCoroutine(setBossTriggers(num, boss));
		gameObject2.gameObject.GetComponent<FireHydrantRocketScript>().StartCoroutine(setMovePathRotations(num + 0.3f, path, gameObject2));
	}

	private IEnumerator setMovePathRotations(float time, Vector3[] pathNodes, GameObject gameGO)
	{
		float nodeInterval = time / (float)(pathNodes.Length - 1);
		for (int i = 1; i < pathNodes.Length - 1; i++)
		{
			yield return new WaitForSeconds(nodeInterval);
			Vector3 targetPosition = pathNodes[i + 1] - gameGO.gameObject.transform.position;
			Quaternion rotation = Quaternion.LookRotation(targetPosition, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			gameGO.transform.rotation = rotation;
		}
	}

	private IEnumerator setBossTriggers(float itime, BossScript theBoss)
	{
		theBoss.SetCollidersTrigger(flag: true);
		yield return new WaitForSeconds(itime);
		theBoss.SetCollidersTrigger(flag: false);
	}

	private IEnumerator HitDiminish()
	{
		while (true)
		{
			yield return new WaitForSeconds(hitDiminishRate);
			HitCount--;
		}
	}

	private IEnumerator BreakHold()
	{
		yield return new WaitForSeconds(holdBossTime);
		BossScript BS = PlayScene.instance.GetBoss();
		HitCount = 0;
		DettachBoss();
		AttachRocketToBoss();
		yield return new WaitForSeconds(0.2f);
		BS.isBossDrasticEffect = false;
		GHTool.PlaySound(launchBossSound);
		HitCount = 0;
	}
}
