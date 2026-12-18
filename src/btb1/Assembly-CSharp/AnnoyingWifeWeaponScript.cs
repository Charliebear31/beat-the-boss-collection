using System.Collections;
using UnityEngine;

public class AnnoyingWifeWeaponScript : SlashWeaponScript
{
	private double updateTime = 0.02;

	private double timestamp;

	private double updateFireTime = 0.15;

	private double Firetimestamp;

	private double updateReloadTime = 1.5;

	private double Reloadtimestamp;

	public GameObject mouthRef;

	public GameObject rightHandRef;

	public GameObject leftHandRef;

	public GameObject leftFootRef;

	public GameObject rightFootRef;

	public GameObject head;

	public GameObject Ammo;

	public GameObject soundWaveEmmiter;

	public GameObject eyeFire1;

	public GameObject eyeFire2;

	private int gibberishCount;

	private int maxGibberishCount = 11;

	public int maxGibberishLvl1 = 11;

	public int maxGibberishLvl2 = 17;

	public int maxGibberishLvl3 = 25;

	private int resetCounts;

	public int CountBeforeReset = 5;

	private bool canLeave;

	private bool isLeaving;

	private bool hasLanded;

	protected override void Awake()
	{
		base.Awake();
		Firetimestamp = Time.time;
		if (currentLevel == 0)
		{
			maxGibberishCount = maxGibberishLvl1;
		}
		else if (currentLevel == 1)
		{
			maxGibberishCount = maxGibberishLvl2;
		}
		else if (currentLevel == 2)
		{
			maxGibberishCount = maxGibberishLvl3;
		}
		mouthRef.GetComponent<GHSpriteAnimationScript>().enabled = false;
		StartCoroutine(ReadyPhysics());
	}

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
		if ((double)Time.fixedTime - timestamp > updateTime)
		{
			timestamp = Time.time;
		}
		if ((double)Time.fixedTime - Firetimestamp > updateFireTime && gibberishCount < maxGibberishCount && resetCounts < CountBeforeReset + 1 && !isLeaving && hasLanded)
		{
			GetComponent<AudioRepeat>().volume = 1f;
			Firetimestamp = Time.time;
			Vector3 position = mouthRef.transform.position;
			position.z -= 0.12f;
			GameObject gameObject = Object.Instantiate(Ammo, position, Quaternion.identity) as GameObject;
			gameObject.GetComponent<GibberishWeaponScript>().currentLevel = currentLevel;
			if (Random.Range(0, 100) < 10)
			{
				gameObject.GetComponent<GibberishWeaponScript>().setRandomText();
				gameObject.GetComponent<GHSpriteAnimationScript>().isAnimating = false;
				int spriteIdByName = gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("semiTransparentSquare");
				gameObject.GetComponent<tk2dSprite>().spriteId = spriteIdByName;
			}
			mouthRef.gameObject.transform.parent.GetComponent<Rigidbody>().AddForce(0f, -800f, 0f);
			rightHandRef.GetComponent<Rigidbody>().AddForce(0f, 360f, 0f);
			leftHandRef.GetComponent<Rigidbody>().AddForce(0f, 360f, 0f);
			gibberishCount++;
			if (gibberishCount >= maxGibberishCount)
			{
				GetComponent<AudioRepeat>().volume = 0f;
				GetComponent<AudioRepeat>().isEnabled = false;
				soundWaveEmmiter.GetComponent<ParticleEmitter>().emit = false;
				mouthRef.GetComponent<GHSpriteAnimationScript>().enabled = false;
				mouthRef.GetComponent<GHSpriteAnimationScript>().SetFrame(1);
				Reloadtimestamp = Time.time;
				canLeave = true;
			}
		}
		if ((double)Time.fixedTime - Reloadtimestamp > updateReloadTime && gibberishCount >= maxGibberishCount && resetCounts < CountBeforeReset && !isLeaving)
		{
			Reloadtimestamp = Time.time;
			gibberishCount = 0;
			GetComponent<AudioRepeat>().volume = 1f;
			GetComponent<AudioRepeat>().isEnabled = true;
			mouthRef.GetComponent<GHSpriteAnimationScript>().SetFrame(1);
			mouthRef.GetComponent<GHSpriteAnimationScript>().enabled = true;
			soundWaveEmmiter.GetComponent<ParticleEmitter>().emit = true;
			resetCounts++;
			StartCoroutine(AngryPS());
			canLeave = false;
		}
	}

	public override void DestroyWeapon(bool autoDestoried)
	{
		StartCoroutine(SelfDestruct());
	}

	public void ResetAnnoyingWife()
	{
		MonoBehaviour.print("reset action called");
		if (resetCounts >= CountBeforeReset)
		{
			StartCoroutine(AngryPS());
			resetCounts = 0;
		}
	}

	private IEnumerator SelfDestruct()
	{
		while (!canLeave)
		{
			yield return new WaitForSeconds(1f);
			MonoBehaviour.print("trying to leave");
		}
		isLeaving = true;
		if (Random.Range(0, 100) < 50)
		{
			rightHandRef.GetComponent<Rigidbody>().AddForce(1000f, 9360f, 0f);
			leftHandRef.GetComponent<Rigidbody>().AddForce(1000f, 9360f, 0f);
		}
		else
		{
			rightHandRef.GetComponent<Rigidbody>().AddForce(-1000f, 9360f, 0f);
			leftHandRef.GetComponent<Rigidbody>().AddForce(-1000f, 9360f, 0f);
		}
		head.GetComponent<Collider>().isTrigger = true;
		rightHandRef.GetComponent<Collider>().isTrigger = true;
		leftHandRef.GetComponent<Collider>().isTrigger = true;
		leftFootRef.GetComponent<Collider>().isTrigger = true;
		rightFootRef.GetComponent<Collider>().isTrigger = true;
		yield return new WaitForSeconds(1.5f);
		Object.Destroy(base.gameObject);
	}

	private IEnumerator ReadyPhysics()
	{
		yield return new WaitForSeconds(0.8f);
		head.GetComponent<Collider>().isTrigger = false;
		rightHandRef.GetComponent<Collider>().isTrigger = false;
		leftHandRef.GetComponent<Collider>().isTrigger = false;
		leftFootRef.GetComponent<Collider>().isTrigger = false;
		rightFootRef.GetComponent<Collider>().isTrigger = false;
		hasLanded = true;
		mouthRef.GetComponent<GHSpriteAnimationScript>().SetFrame(1);
		mouthRef.GetComponent<GHSpriteAnimationScript>().enabled = true;
		soundWaveEmmiter.GetComponent<ParticleEmitter>().emit = true;
		GetComponent<AudioRepeat>().volume = 1f;
		GetComponent<AudioRepeat>().isEnabled = true;
		StartCoroutine(AngryPS());
	}

	private IEnumerator AngryPS()
	{
		eyeFire1.GetComponent<ParticleEmitter>().emit = true;
		eyeFire2.GetComponent<ParticleEmitter>().emit = true;
		yield return new WaitForSeconds(1f);
		eyeFire1.GetComponent<ParticleEmitter>().emit = false;
		eyeFire2.GetComponent<ParticleEmitter>().emit = false;
	}
}
