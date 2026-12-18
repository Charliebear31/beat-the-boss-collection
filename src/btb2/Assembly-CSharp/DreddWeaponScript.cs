using System.Collections;
using UnityEngine;

public class DreddWeaponScript : GunWeaponScript
{
	public GameObject splitGO;

	public AudioClip splitSound;

	public AudioClip firstCreateSound;

	public float fadeTime = 1f;

	private float fadeStart;

	public GameObject[] bulletPS = new GameObject[2];

	public GameObject[] bulletTrailPS = new GameObject[2];

	public GameObject[] splitPS = new GameObject[2];

	public float[] splitAngle = new float[2];

	public int[] splitCount = new int[2];

	public bool split = true;

	public float[] splitTime = new float[2];

	private GameObject thePS;

	private GameObject theTrailPS;

	private float thePSMax;

	private float theTrailPSMax;

	protected override void Start()
	{
		base.Start();
		if (splitAngle[base.weaponLevelInInt] % 2f == 1f)
		{
			splitAngle[base.weaponLevelInInt] += 1f;
		}
		thePS = PlayScene.instance.InstantiateManagedGO(bulletPS[base.weaponLevelInInt], new Vector3(theTransform.position.x, theTransform.position.y, -0.55f), Quaternion.identity);
		if (thePS != null)
		{
			thePS.transform.parent = theTransform;
			thePSMax = thePS.GetComponent<ParticleSystem>().startSize;
		}
		theTrailPS = PlayScene.instance.InstantiateManagedGO(bulletTrailPS[base.weaponLevelInInt], new Vector3(theTransform.position.x, theTransform.position.y, -0.54f), Quaternion.identity);
		if (theTrailPS != null)
		{
			theTrailPS.transform.parent = theTransform;
			theTrailPSMax = theTrailPS.GetComponent<ParticleEmitter>().maxEmission;
		}
		if (split)
		{
			GHTool.PlaySound(firstCreateSound, theTransform.position);
			SplitBullet();
		}
		fadeStart = -1f;
		doTimedDeath();
	}

	protected void SplitBullet()
	{
		StartCoroutine(WaitAndSplitBullet(splitTime[base.weaponLevelInInt]));
	}

	protected IEnumerator WaitAndSplitBullet(float waitSeconds)
	{
		yield return new WaitForSeconds(waitSeconds);
		if (!hasCollided)
		{
			doTimedDeath();
		}
		PlayScene.instance.InstantiateManagedGO(splitPS[base.weaponLevelInInt], theTransform.position, Quaternion.identity);
		Vector3 launchVector = thePhysics.velocity;
		for (int i = 0; i < splitCount[base.weaponLevelInInt]; i++)
		{
			float randomRotation = (0f - splitAngle[base.weaponLevelInInt]) * 0.5f + splitAngle[base.weaponLevelInInt] * ((float)i / (float)splitCount[base.weaponLevelInInt]);
			GameObject resultGO2 = null;
			if (randomRotation != 0f)
			{
				resultGO2 = WeaponManagerHandler.InstantiateWeapon(splitGO);
				DreddWeaponScript result = resultGO2.GetComponent<DreddWeaponScript>();
				result.split = false;
				result.InitWeaponScript(theTransform.position, base.weaponLevelInInt);
				launchVector = thePhysics.velocity;
				launchVector = Quaternion.Euler(0f, 0f, randomRotation) * launchVector;
				Transform RT = result.transform;
				result.rigidbody.velocity = launchVector;
				Quaternion rotation = Quaternion.LookRotation(launchVector, new Vector3(0f, 0f, -1f));
				rotation.x = 0f;
				rotation.y = 0f;
				RT.rotation = rotation;
				RT.position += launchVector.normalized * 0.05f;
			}
		}
		GHTool.PlaySound(splitSound, theTransform.position);
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (hasCollided)
		{
			return;
		}
		GameObject gameObject = null;
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			gameObject = GetExplosionPrefabOnBoss();
			GHTool.PlaySound(collideBossSounds, iCollision.transform.position);
			SendBossDamage(iCollision);
			hasCollided = true;
			doFadeDeath();
			if ((bool)iCollision.gameObject.rigidbody)
			{
				iCollision.gameObject.rigidbody.AddExplosionForce(explosionForce, theTransform.position, explosionRadius, explosionUpwardMult);
			}
		}
		else if (iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			gameObject = GetExplosionPrefabOnWall();
			GHTool.PlaySound(collideWallSounds, iCollision.transform.position);
		}
		Vector3 position = theTransform.position;
		if (explosionPSInFrontOfBoss)
		{
			position.z = -0.7f;
		}
		if (gameObject != null)
		{
			PlayScene.instance.InstantiateManagedGO(gameObject, position, Quaternion.identity);
		}
	}

	protected override void Update()
	{
		HandleFade();
		base.Update();
	}

	protected void doFadeDeath()
	{
		float time = Time.time;
		if (time < fadeStart && fadeStart > 0f)
		{
			fadeStart = Time.time;
		}
	}

	protected void doTimedDeath()
	{
		float time = Time.time;
		fadeStart = Time.time + destroyTime - fadeTime * 3f;
	}

	protected void HandleFade()
	{
		float time = Time.time;
		if (time >= fadeStart)
		{
			hasCollided = true;
			float num = 1f - (time - fadeStart) / fadeTime;
			if (time > fadeStart + fadeTime)
			{
				num = 0f;
			}
			ParticleSystem[] componentsInChildren = base.gameObject.GetComponentsInChildren<ParticleSystem>();
			ParticleSystem[] array = componentsInChildren;
			foreach (ParticleSystem particleSystem in array)
			{
				particleSystem.startSize = thePSMax * num;
			}
			ParticleEmitter[] componentsInChildren2 = base.gameObject.GetComponentsInChildren<ParticleEmitter>();
			ParticleEmitter[] array2 = componentsInChildren2;
			foreach (ParticleEmitter particleEmitter in array2)
			{
				particleEmitter.minEmission = 0f;
				particleEmitter.maxEmission = 0f;
			}
		}
	}

	private void FixedUpdate()
	{
		thePhysics.AddForce(-2.5f * Physics.gravity);
		if (!hasCollided)
		{
		}
	}
}
