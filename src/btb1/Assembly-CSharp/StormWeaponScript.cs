using UnityEngine;

public class StormWeaponScript : WeaponScript
{
	private StormType stormType;

	public float fixedY = 1.5f;

	public float[] destroyTimeByLevel = new float[3] { 60f, 120f, 180f };

	private float destroyTimer;

	public float maxSpeed = 2f;

	public float acceleration = 0.01f;

	public float deceleration = 0.03f;

	private float currentSpeed;

	public float rainTime = 5f;

	private float rainTimer;

	public float timeBetweenDrops = 0.5f;

	private float betweenDropsTimer;

	public float dropSpread = 1.5f;

	public GameObject rainPS;

	private GameObject rainInstance;

	private bool isRaining;

	public GameObject rainDrops;

	public GameObject snowPS;

	private GameObject snowInstance;

	public GameObject snowFlakes;

	public GameObject lightningAngryCloudPS;

	private GameObject lightningCloudInstance;

	public GameObject lightningPrefab;

	public float timeBetweenLightning = 1.5f;

	private float betweenLightningTimer;

	public float chanceOfSnow = 0.3f;

	public float chanceOfLightning = 0.3f;

	public AudioClip lightningSound;

	public AudioClip rainSound;

	private GameObject darkCloud;

	protected override void Start()
	{
		base.Start();
		Vector3 position = base.transform.position;
		position.y = fixedY;
		position.z -= 0.4f;
		base.transform.position = position;
		base.transform.rotation = Quaternion.identity;
		destroyTimer = destroyTimeByLevel[currentLevel];
		Transform transform = base.transform.FindChild("DarkCloud");
		if (transform != null)
		{
			darkCloud = transform.gameObject;
		}
		if (darkCloud != null)
		{
			GameController.instance.ghTool.FadeTo(darkCloud, 0f, 0f);
		}
	}

	protected override void Update()
	{
		base.Update();
		destroyTimer -= Time.deltaTime;
		if (destroyTimer <= 0f && !isRaining)
		{
			GetComponent<AutoDestroyObject>().destroyTime = 0.01f;
			GetComponent<AutoDestroyObject>().enabled = true;
			GetComponent<GHDraggableObject>().isDraggable = false;
		}
		Vector3 position = base.transform.position;
		float num = ((!(bossHead != null)) ? 0f : bossHead.transform.position.x);
		float num2 = position.x;
		if (currentSpeed > maxSpeed)
		{
			currentSpeed = maxSpeed;
		}
		if (currentSpeed < 0f)
		{
			currentSpeed = 0f;
		}
		if (num2 == num)
		{
			currentSpeed -= deceleration;
		}
		else if (Mathf.Abs(num2 - num) < currentSpeed)
		{
			position.x = num;
			base.transform.position = position;
			currentSpeed -= deceleration;
		}
		else if (num < num2)
		{
			currentSpeed += acceleration;
			num2 = (position.x = num2 - currentSpeed);
			base.transform.position = position;
		}
		else if (num > num2)
		{
			currentSpeed += acceleration;
			num2 = (position.x = num2 + currentSpeed);
			base.transform.position = position;
		}
		if (!isRaining)
		{
			if (!GetComponent<GHDraggableObject>().isBeingDragged)
			{
				return;
			}
			MonoBehaviour.print("make it rain");
			stormType = StormType.rain;
			if (currentLevel > 0 && Random.value < chanceOfSnow)
			{
				stormType = StormType.snow;
			}
			if (currentLevel > 1 && Random.value < chanceOfLightning)
			{
				stormType = StormType.lightning;
				betweenLightningTimer = timeBetweenLightning;
			}
			isRaining = true;
			rainTimer = rainTime;
			if (stormType == StormType.rain || stormType == StormType.lightning)
			{
				if (rainInstance == null && rainPS != null)
				{
					rainInstance = Object.Instantiate(rainPS, base.transform.position + Vector3.forward * 0.3f, Quaternion.identity) as GameObject;
					rainInstance.transform.parent = base.transform;
				}
				if (rainInstance != null)
				{
					rainInstance.GetComponent<ParticleEmitter>().emit = true;
				}
				if (rainSound != null)
				{
					GHUtility.PlaySound(rainSound, (stormType != StormType.lightning) ? 0.75f : 1f);
				}
				if (stormType == StormType.lightning)
				{
					if (lightningCloudInstance == null && lightningAngryCloudPS != null)
					{
						lightningCloudInstance = Object.Instantiate(lightningAngryCloudPS, base.transform.position + Vector3.forward * 0.3f + Vector3.down * 0.1f, Quaternion.identity) as GameObject;
						lightningCloudInstance.transform.parent = base.transform;
					}
					if (lightningCloudInstance != null)
					{
						lightningCloudInstance.GetComponent<ParticleEmitter>().emit = true;
					}
					if (darkCloud != null)
					{
						GameController.instance.ghTool.FadeTo(darkCloud, 1f, 0.75f);
					}
				}
			}
			else if (stormType == StormType.snow)
			{
				if (snowInstance == null && snowPS != null)
				{
					snowInstance = Object.Instantiate(snowPS, base.transform.position + Vector3.forward * 0.3f, Quaternion.identity) as GameObject;
					snowInstance.transform.parent = base.transform;
				}
				if (snowInstance != null)
				{
					snowInstance.GetComponent<ParticleEmitter>().emit = true;
				}
			}
			return;
		}
		rainTimer -= Time.deltaTime;
		if (rainTimer < 0f)
		{
			isRaining = false;
			if (rainInstance != null)
			{
				rainInstance.GetComponent<ParticleEmitter>().emit = false;
			}
			if (snowInstance != null)
			{
				snowInstance.GetComponent<ParticleEmitter>().emit = false;
			}
			if (lightningCloudInstance != null)
			{
				lightningCloudInstance.GetComponent<ParticleEmitter>().emit = false;
			}
			if (darkCloud != null)
			{
				GameController.instance.ghTool.FadeTo(darkCloud, 0f, 2.3f);
			}
			return;
		}
		betweenDropsTimer -= Time.deltaTime;
		if (stormType == StormType.rain || stormType == StormType.lightning)
		{
			if (rainDrops != null && betweenDropsTimer <= 0f)
			{
				Vector3 position2 = base.transform.position;
				position2.x += (Random.value - 0.5f) * dropSpread;
				GameObject gameObject = Object.Instantiate(rainDrops, position2, Quaternion.identity) as GameObject;
				gameObject.GetComponent<WeaponScript>().currentLevel = currentLevel;
				betweenDropsTimer = timeBetweenDrops;
			}
		}
		else if (stormType == StormType.snow && snowFlakes != null && betweenDropsTimer <= 0f)
		{
			Vector3 position3 = base.transform.position;
			position3.x += (Random.value - 0.5f) * dropSpread;
			GameObject gameObject2 = Object.Instantiate(snowFlakes, position3, Quaternion.identity) as GameObject;
			gameObject2.GetComponent<WeaponScript>().currentLevel = currentLevel;
			betweenDropsTimer = timeBetweenDrops;
		}
		betweenLightningTimer -= Time.deltaTime;
		if (stormType == StormType.lightning && lightningPrefab != null && betweenLightningTimer <= 0f)
		{
			betweenLightningTimer = timeBetweenLightning;
			Vector3 position4 = base.transform.position;
			position4 += Vector3.down * 4f;
			position4.z += 0.4f;
			GameObject gameObject3 = Object.Instantiate(lightningPrefab, position4, Quaternion.identity) as GameObject;
			if (lightningSound != null)
			{
				GHUtility.PlaySound(lightningSound, base.transform.position);
			}
			if (bossHead != null && Mathf.Abs(num - num2) < 0.5f && bossHead.transform.position.y <= base.transform.position.y)
			{
				SendBossDamage(bossHead);
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position4);
			}
		}
	}
}
