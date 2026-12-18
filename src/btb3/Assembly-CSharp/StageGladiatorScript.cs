using System;
using System.Collections;
using UnityEngine;

public class StageGladiatorScript : StageScript
{
	protected enum GodWeapons
	{
		Lightning,
		Meteors,
		Earthquake
	}

	public BackgroundNPCLWFScript[] NPCs;

	public float upvoteChance = 0.5f;

	public float deathPSChance = 0.5f;

	public GladiatorPersonScript[] gladiatorCrowd;

	public GameObject downvotePrefab;

	public float downvotePrefabHeight;

	public AudioClip[] downvoteSound;

	public GameObject upvotePrefab;

	public float upvotePrefabHeight;

	public AudioClip[] upvoteSound;

	public int dropCoins = 5;

	public float godTime = 30f;

	public float moveGodTime = 1f;

	public float holdGodTime = 5f;

	public GameObject backgroundImage;

	public StageObjectLWFScript godLWF;

	public AudioClip[] godBoom;

	public AudioClip[] godAttackSound;

	public float shakeIntensity = 0.115f;

	public float shakeDecay = 0.1f;

	public float darkSkyAlpha = 0.6f;

	public float[] shakeTimes = new float[4] { 0.77f, 0.63f, 0.97f, 2.13f };

	public GameObject lightningPrefab;

	public float lightningLaunchForce = 400f;

	public Transform[] lightningPositions;

	public GameObject meteorPrefab;

	public float meteorLaunchForce = 200f;

	public Transform[] meteorPositions;

	public AudioClip EarthquakeSound;

	public float earthquakeAutoFire = 0.3f;

	public float earthquakeInitialAutoFire;

	public GameObject earthquakePrefab;

	public GameObject eartquakeWallPS;

	public float earthquakeShakeIntensity = 0.05f;

	protected AudioSource quakeSound;

	protected Bounds cameraBounds;

	protected BossScript boss;

	protected int crowdSize;

	protected Vector3 POS_IPAD_PLATFORM = new Vector3(0f, -0.903f, -0.1f);

	protected override void Start()
	{
		base.Start();
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
		crowdSize = gladiatorCrowd.Length;
		boss = PlayScene.instance.GetBoss();
		StartCoroutine(SummonGod());
	}

	protected void OnDestroy()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Remove(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
	}

	protected void BossDeathHandler(bool iIsDramaticKill, WeaponID iWeaponID, BodyPart iBodyPart, bool iHadCrown)
	{
		bool flag = false;
		if (UnityEngine.Random.value <= deathPSChance)
		{
			flag = true;
		}
		if (UnityEngine.Random.value < upvoteChance)
		{
			SoundManager.instance.PlaySound(upvoteSound, Vector3.zero);
			for (int i = 0; i < crowdSize; i++)
			{
				if (gladiatorCrowd[i] != null)
				{
					StartCoroutine(gladiatorCrowd[i].Upvote());
					if (flag)
					{
						PlayScene.instance.DropCoinsOnGround(dropCoins, gladiatorCrowd[i].transform.position);
					}
				}
			}
			if (flag && upvotePrefab != null)
			{
				PlayScene.instance.InstantiateManagedGO(upvotePrefab, new Vector3(0f, upvotePrefabHeight, -0.5f), Quaternion.Euler(new Vector3(270f, 0f, 0f)));
			}
			return;
		}
		SoundManager.instance.PlaySound(downvoteSound, Vector3.zero);
		for (int j = 0; j < crowdSize; j++)
		{
			if (!(gladiatorCrowd[j] != null))
			{
				continue;
			}
			StartCoroutine(gladiatorCrowd[j].Downvote());
			if (flag)
			{
				if (boss == null)
				{
					boss = PlayScene.instance.GetBoss();
				}
				if (boss != null && j % 2 == 0)
				{
					Vector3 forward = gladiatorCrowd[j].gameObject.transform.position - boss.transform.position - boss.body.transform.position;
					forward.y = 0f;
					Quaternion iRotation = Quaternion.LookRotation(forward);
					PlayScene.instance.InstantiateManagedGO(downvotePrefab, gladiatorCrowd[j].gameObject.transform.position, iRotation);
				}
			}
		}
	}

	protected IEnumerator SummonGod()
	{
		yield return new WaitForSeconds(godTime);
		PlayScene.instance.mainCameraScript.shakeCamera(shakeIntensity, shakeDecay);
		float lightPos = backgroundImage.transform.position.z - 0.001f;
		PlayScene.instance.whiteLightController.SetPosition(lightPos);
		PlayScene.instance.whiteLightController.SetAlpha(darkSkyAlpha, moveGodTime, Color.black);
		godLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim0, loop: false);
		int numShakes = shakeTimes.Length;
		if (numShakes == 0)
		{
			SoundManager.instance.PlaySound(godBoom, Vector3.zero);
			yield return new WaitForSeconds(moveGodTime);
		}
		else
		{
			for (int i = 0; i < numShakes; i++)
			{
				SoundManager.instance.PlaySound(godBoom, Vector3.zero);
				yield return new WaitForSeconds(shakeTimes[i]);
				PlayScene.instance.mainCameraScript.shakeCamera(shakeIntensity, shakeDecay);
			}
		}
		godLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim1, loop: true);
		SoundManager.instance.PlaySound(godAttackSound, Vector3.zero);
		StartCoroutine(GodSendWeapons());
		yield return new WaitForSeconds(holdGodTime);
		godLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim2, loop: false);
		PlayScene.instance.mainCameraScript.shakeCamera(shakeIntensity, shakeDecay);
		PlayScene.instance.whiteLightController.SetAlpha(0f, moveGodTime, Color.black);
		yield return new WaitForSeconds(moveGodTime);
		StartCoroutine(SummonGod());
	}

	protected IEnumerator GodSendWeapons()
	{
		GodWeapons chosenWeapon = GodWeapons.Lightning;
		Transform[] weaponPositions = lightningPositions;
		float weaponChance = UnityEngine.Random.value;
		if (UnityEngine.Random.value <= 0.33f)
		{
			chosenWeapon = GodWeapons.Meteors;
			weaponPositions = meteorPositions;
		}
		else if (UnityEngine.Random.value <= 0.66f)
		{
			chosenWeapon = GodWeapons.Earthquake;
		}
		if (chosenWeapon == GodWeapons.Earthquake)
		{
			cameraBounds = new Bounds(PlayScene.instance.mainCamera.transform.position, new Vector3(3f, 2f, 0f));
			InvokeRepeating("LaunchEarthQuake", earthquakeInitialAutoFire, earthquakeAutoFire);
			PlayScene.instance.mainCameraScript.shakeCamera(earthquakeShakeIntensity, 0f);
			quakeSound = SoundManager.instance.PlaySound(EarthquakeSound);
			if (quakeSound != null)
			{
				quakeSound.loop = true;
			}
			yield return new WaitForSeconds(holdGodTime);
			CancelInvoke("LaunchEarthQuake");
			if (quakeSound != null)
			{
				quakeSound.Stop();
			}
			yield break;
		}
		int numPositions = weaponPositions.Length;
		float launchTime = holdGodTime / (float)numPositions;
		for (int i = 0; i <= numPositions; i++)
		{
			if (i > 0)
			{
				yield return new WaitForSeconds(launchTime);
			}
			Vector3 launchPosition = Vector3.zero;
			if (i == numPositions)
			{
				if (boss == null)
				{
					boss = PlayScene.instance.GetBoss();
				}
				if (boss != null)
				{
					launchPosition = boss.head.transform.position;
				}
			}
			else
			{
				launchPosition = weaponPositions[i].position;
			}
			switch (chosenWeapon)
			{
			case GodWeapons.Lightning:
				LaunchLightning(launchPosition);
				break;
			case GodWeapons.Meteors:
				LaunchMeteor(launchPosition);
				break;
			}
		}
		yield return new WaitForSeconds(launchTime);
	}

	protected void LaunchLightning(Vector3 weaponPosition)
	{
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(lightningPrefab);
		if (gameObject != null)
		{
			WeaponScript component = gameObject.GetComponent<WeaponScript>();
			Vector3 position = PlayScene.instance.mainCamera.transform.position;
			Vector3 zero = Vector3.zero;
			Vector3 zero2 = Vector3.zero;
			float y = PlayScene.instance.mainCamera.orthographicSize * 1.5f;
			Vector3 vector = new Vector3(weaponPosition.x, y, 0f);
			zero = weaponPosition - vector;
			zero2 = vector;
			component.InitWeaponScript(zero2, 0);
			Vector3 zero3 = Vector3.zero;
			zero3 = zero;
			component.GetComponent<Rigidbody>().AddForce(zero3.normalized * lightningLaunchForce, ForceMode.Acceleration);
		}
	}

	protected virtual void LaunchMeteor(Vector3 weaponPosition)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(meteorPrefab);
		WeaponScript component = gameObject.GetComponent<WeaponScript>();
		component.InitializeCustomization(SkinID.None);
		Vector3 position = PlayScene.instance.mainCamera.transform.position;
		Vector3 vector = weaponPosition;
		float num = ((!(position.x > vector.x)) ? (-1f) : 1f);
		Vector3 vector2 = new Vector3(position.x + UnityEngine.Random.Range(0.75f, 2f) * num, position.y + 1.5f, 0f);
		component.InitWeaponScript(vector2, 0);
		Vector3 vector3 = vector - vector2;
		Vector3 forward = vector3;
		component.GetComponent<Rigidbody>().AddForce(forward.normalized * meteorLaunchForce, ForceMode.Acceleration);
		Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		component.transform.rotation = rotation;
	}

	protected virtual void LaunchEarthQuake()
	{
		Vector3 iWeaponPosition = new Vector3(UnityEngine.Random.Range(cameraBounds.min.x, cameraBounds.max.x), UnityEngine.Random.Range(cameraBounds.min.y, cameraBounds.max.y), -0.54f);
		GameObject gameObject = UnityEngine.Object.Instantiate(earthquakePrefab);
		WeaponScript weaponScript = null;
		if (gameObject != null)
		{
			weaponScript = gameObject.GetComponent<WeaponScript>();
			weaponScript.InitWeaponScript(iWeaponPosition, 0);
		}
		if (!(eartquakeWallPS != null))
		{
			return;
		}
		Vector3 vector = Vector3.zero;
		Quaternion rotation = Quaternion.identity;
		if (UnityEngine.Random.value < 0.5f)
		{
			float value = UnityEngine.Random.value;
			vector = new Vector3(UnityEngine.Random.Range(cameraBounds.min.x, cameraBounds.max.x), (!(value < 0.5f)) ? cameraBounds.max.y : cameraBounds.min.y, -0.7f);
		}
		else
		{
			float value2 = UnityEngine.Random.value;
			vector = new Vector3((!(value2 < 0.5f)) ? cameraBounds.max.x : cameraBounds.min.x, UnityEngine.Random.Range(cameraBounds.min.y, cameraBounds.max.y), -0.7f);
			rotation = Quaternion.Euler(0f, 0f, 90f * ((!(value2 < 0.5f)) ? 1f : (-1f)));
		}
		UnityEngine.Object.Instantiate(eartquakeWallPS, vector, rotation);
		Collider[] array = Physics.OverlapSphere(vector, weaponScript.explosionRadius);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if ((bool)collider && (bool)collider.GetComponent<Rigidbody>())
			{
				collider.GetComponent<Rigidbody>().AddExplosionForce(weaponScript.explosionForce, vector, weaponScript.explosionRadius, weaponScript.explosionUpwardMult);
			}
		}
	}
}
