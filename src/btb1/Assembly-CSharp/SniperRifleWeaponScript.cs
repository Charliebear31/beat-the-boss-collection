using System.Collections;
using UnityEngine;

public class SniperRifleWeaponScript : WeaponScript
{
	public float speed = 1f;

	public float sniperHorizontalBoundary = 1.4f;

	public float sniperVerticalBoundary = 1f;

	public float bulletRadius = 0.5f;

	public float[] timeBetweenShots = new float[3] { 0.5f, 0.5f, 0.5f };

	public float[] reloadTime = new float[3] { 0.5f, 0.5f, 0.5f };

	public int[] shotsPerCLip = new int[3] { 1, 5, 10 };

	private float betweenShotsTimer;

	private float reloadTimer;

	private bool isReloading;

	private int ammo;

	public AudioClip fireSound;

	public AudioClip reloadSound;

	public GameObject prefabRemainsOnBoss;

	public AudioClip headShotSound;

	private Vector3 initialAcceleration = Vector3.zero;

	private bool firstWeaponAction = true;

	protected override void Start()
	{
		base.Start();
		Vector3 position = base.transform.position;
		position.z = -3f;
		base.transform.position = position;
		ammo = shotsPerCLip[currentLevel];
		if (currentLevel == 1)
		{
			GetComponent<tk2dSprite>().spriteId = GetComponent<tk2dSprite>().GetSpriteIdByName("sniperOverlay1");
		}
		else if (currentLevel == 2)
		{
			GetComponent<tk2dSprite>().spriteId = GetComponent<tk2dSprite>().GetSpriteIdByName("sniperOverlay2");
		}
		initialAcceleration.x = Input.acceleration.x;
		initialAcceleration.y = Input.acceleration.y;
		if (Mathf.Abs(initialAcceleration.x) > 0.9f)
		{
			if (initialAcceleration.x > 0f)
			{
				initialAcceleration.x = 0.9f;
			}
			else
			{
				initialAcceleration.x = -0.9f;
			}
		}
		if (Mathf.Abs(initialAcceleration.y) > 0.9f)
		{
			if (initialAcceleration.y > 0f)
			{
				initialAcceleration.y = 0.9f;
			}
			else
			{
				initialAcceleration.y = -0.9f;
			}
		}
		MonoBehaviour.print(string.Concat(initialAcceleration, " IA"));
	}

	protected override void Update()
	{
		betweenShotsTimer -= Time.deltaTime;
		reloadTimer -= Time.deltaTime;
		if (ammo <= 0)
		{
			isReloading = true;
			reloadTimer = reloadTime[currentLevel];
			ammo = shotsPerCLip[currentLevel];
			StartCoroutine(WaitAndPlayReloadSound());
		}
		if (isReloading && reloadTimer <= 0f)
		{
			isReloading = false;
		}
		base.Update();
		Vector3 zero = Vector3.zero;
		zero.x = Input.acceleration.x;
		zero.y = Input.acceleration.y;
		zero.x -= initialAcceleration.x;
		zero.y -= initialAcceleration.y;
		if (zero.x < 0f)
		{
			zero.x = zero.x / (-1f - initialAcceleration.x) * -1f;
		}
		else
		{
			zero.x = zero.x / (1f - initialAcceleration.x) * 1f;
		}
		if (zero.y < 0f)
		{
			zero.y = zero.y / (-1f - initialAcceleration.y) * -1f;
		}
		else
		{
			zero.y = zero.y / (1f - initialAcceleration.y) * 1f;
		}
		if (GameController.instance.isTestMode)
		{
			if (Input.GetKey("left"))
			{
				zero.x = -1f;
			}
			if (Input.GetKey("right"))
			{
				zero.x = 1f;
			}
			if (Input.GetKey("up"))
			{
				zero.y = 1f;
			}
			if (Input.GetKey("down"))
			{
				zero.y = -1f;
			}
		}
		if (zero.sqrMagnitude > 1f)
		{
			zero.Normalize();
		}
		zero *= Time.deltaTime;
		float num = 0f;
		float num2 = 0f;
		float num3 = 0f;
		float num4 = 0f;
		if (GameController.instance.deviceType == DeviceType.iPhone)
		{
			num3 = 2.680391f;
			num4 = 1.8f;
		}
		else if (GameController.instance.deviceType == DeviceType.iPad)
		{
			num3 = 3.01f;
			num4 = 2.4f;
		}
		float num5 = num4;
		if (GameController.instance.deviceType == DeviceType.iPhone)
		{
			num = num3 * (num3 / num5 - 1f);
			num2 = num * 640f / 960f;
		}
		else if (GameController.instance.deviceType == DeviceType.iPad)
		{
			num = num3 * (num3 / num5 - 1f);
			num2 = num * 768f / 1024f;
		}
		num2 += sniperVerticalBoundary;
		num += sniperHorizontalBoundary;
		Vector3 position = base.transform.position + zero * speed;
		if (position.x < 0f - num)
		{
			position.x = 0f - num;
		}
		else if (position.x > num)
		{
			position.x = num;
		}
		if (position.y < 0f - num2)
		{
			position.y = 0f - num2;
		}
		else if (position.y > num2)
		{
			position.y = num2;
		}
		base.transform.position = position;
	}

	public virtual void WeaponAction(Vector3 iTouchEndedPosition, TouchType iTouchType)
	{
		if (firstWeaponAction)
		{
			firstWeaponAction = false;
		}
		else
		{
			if ((iTouchType != 0 && currentLevel != 2) || !(betweenShotsTimer <= 0f) || ammo <= 0 || isReloading)
			{
				return;
			}
			if (fireSound != null)
			{
				GHUtility.PlaySound(fireSound);
			}
			RaycastHit[] array = Physics.RaycastAll(base.transform.position, base.transform.forward, 100f);
			bool flag = false;
			RaycastHit[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				RaycastHit hit = array2[i];
				if (hit.collider.tag == "BodyPart")
				{
					DoShot(hit);
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				MonoBehaviour.print("Missed!");
				AddWallRemains(base.transform.position);
			}
			betweenShotsTimer = timeBetweenShots[currentLevel];
			ammo--;
		}
	}

	protected override void AddWallRemains(Vector3 iPosition)
	{
		if (prefabExplosionOnWall == null || prefabExplosionOnWall.Length <= 0)
		{
			return;
		}
		int num = Random.Range(0, prefabExplosionOnWall.Length);
		if (prefabExplosionOnWall[num] != null)
		{
			GameObject gameObject = GameController.instance.CreateFruitRemains(prefabExplosionOnWall[num], GameController.instance.explosionRemainsWall.transform, iPosition, 0.8f);
			if (gameObject != null)
			{
				gameObject.transform.localPosition = new Vector3(gameObject.transform.localPosition.x, gameObject.transform.localPosition.y, 0f);
			}
		}
	}

	protected virtual void ShowBossRemains(Vector3 iPos, GameObject iObjectToAttach)
	{
		if (!(prefabRemainsOnBoss == null))
		{
			GameController.instance.CreateFruitRemains(prefabRemainsOnBoss, iObjectToAttach.transform, iPos, 0.8f);
		}
	}

	private void DoShot(RaycastHit hit)
	{
		MonoBehaviour.print("Do Shot");
		SendBossDamage(hit.collider);
		ShowBossRemains(base.transform.position, hit.collider.gameObject);
		DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, hit.transform.position);
		if (hit.collider.gameObject.name == bossHead.name)
		{
			float angle = Random.value - 45f;
			Quaternion quaternion = Quaternion.AngleAxis(angle, Vector3.forward);
			Vector3 vector = Vector3.up * explosionForce * explosionUpwardMult;
			vector = quaternion * vector;
			bossHead.rigidbody.AddForce(vector);
			if (headShotSound != null)
			{
				GHUtility.PlaySound(headShotSound);
			}
			MonoBehaviour.print("headshot and force " + vector);
		}
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
	}

	private IEnumerator WaitAndPlayReloadSound()
	{
		yield return new WaitForSeconds(timeBetweenShots[currentLevel]);
		if (reloadSound != null)
		{
			GHUtility.PlaySound(reloadSound);
		}
	}

	public override void DragEndedOnMenuButton()
	{
		base.DragEndedOnMenuButton();
	}
}
