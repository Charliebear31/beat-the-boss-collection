using System.Collections;
using UnityEngine;

public class MultiRocketBulletScript : ArrowWeaponScript
{
	public float randomYRange = 0.3f;

	public float randomXRange = 1.5f;

	public float minTimeInRandom = 10f;

	public float maxTimeInRandom = 15f;

	public float switchRandomPosTime = 1.5f;

	protected bool isSeekingRandom = true;

	public float[] chanceToSeverLimbsOnHit = new float[2];

	protected Vector3 randomPos;

	private Rigidbody thePhysics;

	private Transform cameraT;

	private float cameraAspect;

	private Transform bossBodyT;

	protected override void Start()
	{
		StartCoroutine("AutoDestoryGameObject");
		GHTool.PlaySound(creationSounds, base.transform.position);
		GetComponent<AudioRepeatScript>().StartLoop();
		base.transform.parent = PlayScene.instance.GetCurrentStage().transform;
		thePhysics = base.gameObject.rigidbody;
		cameraT = PlayScene.instance.mainCamera.transform;
		cameraAspect = PlayScene.instance.mainCamera.aspect * PlayScene.instance.mainCamera.orthographicSize;
		SeekToRandomPosition();
		StartCoroutine(changeRandomPos(switchRandomPosTime));
		StartCoroutine(WaitAndSeekToBoss(Random.Range(minTimeInRandom, maxTimeInRandom)));
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (GameModel.IsRatedR() && Random.value < chanceToSeverLimbsOnHit[base.weaponLevelInInt] && iCollision.gameObject.tag == GHConst.TAG_BODY_PART && !iCollision.gameObject.name.Contains("head"))
		{
			PlayScene.instance.GetBoss().SeverBossLimb(iCollision.gameObject);
		}
		base.OnCollisionEnter(iCollision);
	}

	protected void SeekToRandomPosition()
	{
		Vector3 position = cameraT.position;
		randomPos = new Vector3(Random.Range(0f - cameraAspect, cameraAspect) + position.x, Random.Range(0.5f, 1f) + position.y, 0f);
	}

	protected IEnumerator changeRandomPos(float waitSeconds)
	{
		while (isSeekingRandom)
		{
			yield return new WaitForSeconds(Random.Range(waitSeconds, waitSeconds + 0.2f));
			SeekToRandomPosition();
		}
	}

	protected IEnumerator WaitAndSeekToBoss(float waitSeconds)
	{
		yield return new WaitForSeconds(waitSeconds);
		isSeekingRandom = false;
	}

	protected override void Update()
	{
		if (bossBodyT == null)
		{
			bossBodyT = PlayScene.instance.GetBossBodyTransform();
		}
		if (bossBodyT == null)
		{
			return;
		}
		Vector3 vector = ((!isSeekingRandom) ? bossBodyT.position : randomPos);
		if (homingEnabled && thePhysics != null)
		{
			float num = homingForce * Time.deltaTime * thePhysics.mass;
			thePhysics.AddForce((vector - theTransform.position).normalized * num, ForceMode.Force);
			if (thePhysics.velocity != Vector3.zero)
			{
				Quaternion to = Quaternion.LookRotation(thePhysics.velocity, new Vector3(0f, 0f, -1f));
				to.x = 0f;
				to.y = 0f;
				theTransform.rotation = Quaternion.Slerp(theTransform.rotation, to, Time.deltaTime * homingRotateSpeed);
			}
			if (thePhysics.velocity.magnitude > homingMaximumSpeed)
			{
				thePhysics.velocity = thePhysics.velocity.normalized * homingMaximumSpeed;
			}
		}
	}
}
