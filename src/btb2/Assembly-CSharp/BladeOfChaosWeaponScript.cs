using System.Collections;
using UnityEngine;

public class BladeOfChaosWeaponScript : PassThroughWeaponScript
{
	public delegate bool RegisterHit();

	protected double updateTime = 0.02;

	protected double timestamp;

	private bool directionflag = true;

	public double lineUpdateRate = 0.019999999552965164;

	protected double linetimestamp;

	public GameObject dragger;

	public GameObject[] trailParticles;

	public GameObject shinkuHitPS;

	public bool doShinku;

	public int shinkuHits = 6;

	public bool canTimeScale;

	public RegisterHit registerBladeHit;

	private new void Start()
	{
	}

	protected override void Update()
	{
		base.Update();
	}

	public override void OnTriggerEnter(Collider iCollider)
	{
		if (!(iCollider.gameObject.tag == GHConst.TAG_BODY_PART) || hasCollidedBoss)
		{
			return;
		}
		bool flag = registerBladeHit();
		if (doShinku && flag)
		{
			iTween.Pause(base.gameObject);
			StartCoroutine(shinku(iCollider));
			hasCollidedBoss = true;
			return;
		}
		hasCollidedBoss = true;
		StartCoroutine(RunHitCoolDownTimer());
		if (Random.value < 0.3f && GameModel.IsRatedR())
		{
			PlayScene.instance.GetBoss().SeverBossLimb(iCollider.gameObject);
			PlayScene.instance.GetBoss().DelayAttachBossLimbs(3f);
		}
		SendBossDamage(iCollider);
		DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
		GHTool.PlaySound(collideBossSounds, base.transform.position);
	}

	public void StartTrail()
	{
		for (int i = 0; i < trailParticles.Length; i++)
		{
			ParticleSystem component = trailParticles[i].GetComponent<ParticleSystem>();
			component.Play();
		}
	}

	private IEnumerator shinku(Collider iCollider)
	{
		PlayScene.instance.AlterTime(0.6f, 0.5f);
		base.gameObject.AddComponent<FixedJoint>().connectedBody = PlayScene.instance.GetBossBodyTransform().rigidbody;
		Vector3 orgPos = base.transform.position;
		BossScript boss = PlayScene.instance.GetBoss();
		Vector3 bossPosition = PlayScene.instance.GetCurrentBoss().head.transform.position - base.transform.position;
		while (shinkuHits > 0)
		{
			GHTool.MoveBy(base.gameObject, new Vector3(0.05f, 0f, 0f), 0.2f);
			PlayScene.instance.GetBossBodyTransform().rigidbody.AddForce(bossPosition * -1f, ForceMode.VelocityChange);
			if (shinkuHitPS != null)
			{
				PlayScene.instance.InstantiateManagedGO(shinkuHitPS, iCollider.transform.position + new Vector3(0f, 0f, -0.1f), Quaternion.identity);
			}
			PlayScene.instance.mainCameraScript.shakeCamera(0.115f, 0.007f);
			boss.AttackBoss(3.5f, 2f, WoundID.Cut, WeaponID.BladesOfChaos, iCollider.GetComponent<BodyPart>());
			if (collideBossSounds != null)
			{
				GHTool.PlaySound(collideBossSounds, iCollider.transform.position);
			}
			yield return new WaitForSeconds(0.2f);
			base.transform.position = orgPos;
			shinkuHits--;
		}
		Object.Destroy(base.gameObject.GetComponent<FixedJoint>());
		yield return new WaitForSeconds(0.1f);
		iTween.Resume(base.gameObject);
		hasCollidedBoss = false;
		yield return null;
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
	}
}
