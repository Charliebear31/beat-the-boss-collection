using System.Collections;
using UnityEngine;

public class DDDHammerWeaponScript : SlashWeaponScript
{
	public float swingTime = 1f;

	public float swingAngle = 75f;

	public float superSwingTime = 2f;

	public float superSwingAngle = 1080f;

	public int[] superSwingNumber = new int[2] { 10, 15 };

	public float swingHitForce = 3000f;

	public float superSwingHitForce = 6000f;

	public AudioClip[] hitSound;

	public GameObject hammerImage;

	public string hammerName;

	public string superHammerName;

	public ParticleSystem flames;

	protected float swingTimer;

	protected int swingCount;

	protected bool superSwing;

	protected bool superCharging;

	protected bool superStarting;

	protected bool swingingRight;

	private BossScript boss;

	public Transform hammerCenter;

	public float hitTimer;

	private float hitTime;

	public AudioClip superSwingStartClip;

	public AudioClip superSwingSwingClip;

	public AudioClip superSwingEndClip;

	private bool isHeld;

	protected override void Start()
	{
		base.Start();
		superSwing = false;
		swingCount = 0;
		hitTime = 0f;
		boss = PlayScene.instance.GetCurrentBoss();
		flames.enableEmission = false;
	}

	protected override void Update()
	{
		if (hitTime > 0f)
		{
			hitTime -= Time.deltaTime;
		}
		if (!boss)
		{
			boss = PlayScene.instance.GetCurrentBoss();
		}
		if (!superSwing && !superCharging && !superStarting)
		{
			swingTimer += Time.deltaTime;
			if (swingTimer >= swingTime)
			{
				if (boss.bodyTransform.position.x >= base.transform.position.x)
				{
					swingingRight = true;
				}
				else
				{
					swingingRight = false;
				}
				swingTimer = 0f;
				swingCount++;
				if (swingCount >= superSwingNumber[base.weaponLevelInInt])
				{
					swingCount = 0;
					superStarting = true;
				}
			}
			else
			{
				float num = 0f;
				num = ((!(swingTimer < swingTime / 2f)) ? (swingAngle - (swingTimer - swingTime / 2f) / (swingTime / 2f) * swingAngle) : (swingTimer / (swingTime / 2f) * swingAngle));
				if (swingingRight)
				{
					num *= -1f;
				}
				base.transform.RotateAround(base.transform.position + base.transform.rotation * (Vector3.down * dragOffset.y), Vector3.forward, num - base.transform.rotation.eulerAngles.z);
			}
		}
		else if (superStarting)
		{
			GHTool.ChangeSprite(hammerImage, superHammerName);
			flames.enableEmission = true;
			StartCoroutine(Charge());
		}
		else if (superCharging)
		{
			float num2 = 0f;
			base.transform.RotateAround(base.transform.position + base.transform.rotation * (Vector3.down * dragOffset.y), Vector3.forward, num2 - base.transform.rotation.eulerAngles.z);
		}
		else
		{
			swingTimer += Time.deltaTime;
			if (swingTimer >= superSwingTime)
			{
				StartCoroutine(DoneCharge());
				return;
			}
			float num3 = (0f - swingTimer / superSwingTime) * superSwingAngle;
			base.transform.RotateAround(base.transform.position + base.transform.rotation * (Vector3.down * dragOffset.y), Vector3.forward, num3 - base.transform.rotation.eulerAngles.z);
		}
	}

	private IEnumerator Charge()
	{
		superCharging = true;
		superStarting = false;
		if (isHeld)
		{
			SoundManager.instance.PlaySound(superSwingStartClip);
		}
		yield return new WaitForSeconds(1f);
		superSwing = true;
		superCharging = false;
		if (isHeld)
		{
			SoundManager.instance.PlaySound(superSwingSwingClip);
		}
	}

	private IEnumerator DoneCharge()
	{
		swingTimer = 0f;
		superCharging = true;
		superSwing = false;
		flames.enableEmission = false;
		GHTool.ChangeSprite(hammerImage, hammerName);
		if (isHeld)
		{
			SoundManager.instance.PlaySound(superSwingEndClip);
		}
		yield return new WaitForSeconds(1f);
		superStarting = false;
		superCharging = false;
		superSwing = false;
	}

	protected override void OnTriggerEnter(Collider iCollider)
	{
		if (!(hitTime <= 0f) || swingTimer == 0f)
		{
			return;
		}
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			hitTime = hitTimer;
			SendBossDamage(iCollider);
			GameObject gameObject = Object.Instantiate(explosionPSOnBossPrefab[base.weaponLevelInInt], iCollider.gameObject.transform.position, Quaternion.identity);
			Vector3 normalized = (iCollider.gameObject.transform.position - hammerCenter.position).normalized;
			if (superSwing)
			{
				iCollider.gameObject.GetComponent<Rigidbody>().AddForce(normalized * superSwingHitForce);
			}
			else
			{
				iCollider.gameObject.GetComponent<Rigidbody>().AddForce(normalized * swingHitForce);
			}
			PlayScene.instance.mainCameraScript.shakeCamera(0.1f, 0.01f);
			SoundManager.instance.PlaySound(hitSound);
		}
		else if (iCollider.gameObject.tag == GHConst.TAG_WALL)
		{
			PlayScene.instance.mainCameraScript.shakeCamera(0.1f, 0.01f);
			SoundManager.instance.PlaySound(hitSound);
		}
	}

	public override void DoSlash(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos)
	{
		base.DoSlash(iTouchedGO, iBeganPos, iEndedPos);
		isHeld = true;
	}

	public override void DoneSlash()
	{
		base.DoneSlash();
		isHeld = false;
	}
}
