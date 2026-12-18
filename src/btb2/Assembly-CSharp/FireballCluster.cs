using UnityEngine;

public class FireballCluster : WeaponScript
{
	public GameObject fireballPrefab;

	public int[] numOfFireballs = new int[2] { 3, 6 };

	public float timeBetweenFireballs = 1f;

	protected bool charging;

	protected int currentNumOfFireballs;

	protected float timerFireball;

	protected float FiringTimer;

	protected GameObject[] fireballs;

	protected float timerShoot;

	public void setCharge(bool mode)
	{
		charging = mode;
	}

	protected override void Start()
	{
		base.Start();
		timerFireball = timeBetweenFireballs;
		fireballs = new GameObject[numOfFireballs[base.weaponLevelInInt]];
	}

	protected override void Update()
	{
		base.Update();
		float deltaTime = Time.deltaTime;
		if (timerFireball > 0f)
		{
			timerFireball -= deltaTime;
		}
		if (timerShoot > 0f)
		{
			timerShoot -= deltaTime;
		}
		if (charging)
		{
			FiringTimer += deltaTime * 2f;
		}
		else
		{
			FiringTimer -= deltaTime;
		}
		if (FiringTimer <= 0f && currentNumOfFireballs == 0)
		{
			DestroyWeapon();
		}
		if (currentNumOfFireballs < numOfFireballs[base.weaponLevelInInt] && charging && timerFireball <= 0f && fireballPrefab != null)
		{
			fireballs[currentNumOfFireballs] = Object.Instantiate(fireballPrefab, GHConst.POS_OFF_SCREEN, Quaternion.identity) as GameObject;
			Transform transform = fireballs[currentNumOfFireballs].transform;
			WeaponScript component = transform.gameObject.GetComponent<WeaponScript>();
			component.InitWeaponScript(base.transform.position, base.weaponLevelInInt);
			transform.parent = base.transform;
			transform.localPosition = new Vector3(0f, 0.3f, 0f);
			transform.RotateAround(base.transform.position, new Vector3(0f, 0f, 1f), 360f * ((float)currentNumOfFireballs / (float)numOfFireballs[base.weaponLevelInInt]));
			currentNumOfFireballs++;
			timerFireball = timeBetweenFireballs;
		}
		if (FiringTimer <= 0f && currentNumOfFireballs > 0 && timerShoot <= 0f)
		{
			if (fireballs != null && !(fireballs[currentNumOfFireballs - 1] == null))
			{
				fireballs[currentNumOfFireballs - 1].transform.parent = null;
				fireballs[currentNumOfFireballs - 1].GetComponent<FireballWeaponScript>().fire();
				timerShoot = timeBetweenFireballs;
			}
			currentNumOfFireballs--;
		}
		base.transform.Rotate(new Vector3(0f, 0f, 720f) * Time.deltaTime);
	}
}
