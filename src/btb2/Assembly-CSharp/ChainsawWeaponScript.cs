using System.Collections;
using UnityEngine;

public class ChainsawWeaponScript : PointTowardsBossActionMeleeWeapon
{
	private bool isRevvedUp;

	public float timeToRevUp = 0.5f;

	public float[] timeToRevDownByLevel = new float[2] { 2f, 4.5f };

	private bool firstGrab = true;

	public AudioClip onSound;

	public AudioClip offSound;

	private int hitCount;

	public GameObject ripCord;

	private bool isRatedR;

	protected bool restarted;

	public GameObject bloodPrefab;

	public string bloodStringName;

	private int bloodLevel;

	protected override void Start()
	{
		base.Start();
		stopBlades();
		if (GameModel.IsRatedR())
		{
			isRatedR = true;
		}
	}

	protected override void OnDragBegin()
	{
		base.OnDragBegin();
		if (firstGrab)
		{
			firstGrab = false;
			if (onSound != null)
			{
				GHTool.PlaySound(onSound);
			}
			StopAllCoroutines();
			if (ripCord != null)
			{
				StartCoroutine(ripTheCord(0.2f));
			}
			startBlades();
			StartCoroutine(revUpEnum(timeToRevUp));
		}
		else
		{
			restarted = true;
		}
	}

	protected IEnumerator ripTheCord(float duration)
	{
		for (int i = 0; i < 3; i++)
		{
			GHTool.MoveBy(ripCord, 0.2f * (ripCord.transform.localRotation * Vector3.up), duration / 2f);
			yield return new WaitForSeconds(duration / 2f);
			GHTool.MoveBy(ripCord, 0.2f * -(ripCord.transform.localRotation * Vector3.up), duration / 2f);
			yield return new WaitForSeconds(duration / 2f);
		}
	}

	protected override void OnDragEnd()
	{
		StartCoroutine(revDownEnum(timeToRevDownByLevel[base.weaponLevelInInt]));
		base.OnDragEnd();
	}

	protected GameObject getExplosionPSOnBoss(bool basedOnLevel)
	{
		int max = ((!basedOnLevel) ? explosionPSOnBossPrefab.Length : ((base.weaponLevelInInt != 1) ? (explosionPSOnBossPrefab.Length / 2) : explosionPSOnBossPrefab.Length));
		return explosionPSOnBossPrefab[Random.Range(0, max)];
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (collision.gameObject.tag == "BodyPart" && isRevvedUp && !hasCollidedBoss)
		{
			hasCollidedBoss = true;
			StartCoroutine(RunHitCoolDownTimer());
			SendBossDamage(collision);
			DoExplosion(getExplosionPSOnBoss(basedOnLevel: true), explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, collision.transform.position);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
			hitCount++;
			int num = (int)(Random.value * 100f);
			if (hitCount >= 9)
			{
				AddBlood();
				hitCount = 0;
			}
			else if (hitCount >= 6 && num < 30)
			{
				AddBlood();
			}
			else if (hitCount >= 3 && num < 10)
			{
				AddBlood();
			}
		}
	}

	protected void OnCollisionStay(Collision collision)
	{
		if (!(collision.gameObject.tag == "BodyPart") || !isRevvedUp || hasCollidedBoss)
		{
			return;
		}
		hasCollidedBoss = true;
		StartCoroutine(RunHitCoolDownTimer());
		SendBossDamage(collision);
		GHTool.PlaySound(collideBossSounds, base.transform.position);
		DoExplosion(getExplosionPSOnBoss(basedOnLevel: true), explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, collision.transform.position);
		hitCount++;
		int num = (int)(Random.value * 100f);
		if (hitCount >= 9)
		{
			AddBlood();
			hitCount = 0;
		}
		else if (hitCount >= 6 && num < 30)
		{
			AddBlood();
		}
		else if (hitCount >= 3 && num < 10)
		{
			AddBlood();
		}
		if (isRatedR && Random.value < 0.1f)
		{
			if (PlayScene.instance.GetBoss().IsBossDead())
			{
				PlayScene.instance.GetBoss().SeverBossLimb(collision.gameObject, doEvenIfDead: true);
			}
			else if (!collision.gameObject.name.Contains("head"))
			{
				PlayScene.instance.GetBoss().SeverBossLimb(collision.gameObject, doEvenIfDead: true);
			}
		}
	}

	protected virtual void AddBlood()
	{
		if (!GameModel.instance.serverVars.isInReview && !GameModel.instance.BelowLevelToHaveBlood())
		{
			Transform transform = base.gameObject.transform.FindChild("Blood");
			MonoBehaviour.print("transform blood: " + transform);
			GameObject gameObject;
			if (transform == null)
			{
				gameObject = Object.Instantiate(bloodPrefab) as GameObject;
				gameObject.name = "Blood";
				gameObject.transform.parent = base.gameObject.transform;
				gameObject.transform.localPosition = Vector3.back * 0.01f;
				gameObject.transform.localRotation = Quaternion.identity;
				gameObject.transform.localScale = new Vector3(1f, 1f, 1f);
				bloodLevel = 0;
			}
			else
			{
				gameObject = transform.gameObject;
				bloodLevel++;
			}
			tk2dSprite component = gameObject.GetComponent<tk2dSprite>();
			int num = 0;
			if (bloodLevel >= 3)
			{
				num = component.GetSpriteIdByName(bloodStringName + ((base.weaponLevelInInt != 1) ? "1" : "2"));
			}
			else if (bloodLevel == 2)
			{
				num = component.GetSpriteIdByName(bloodStringName + "1");
			}
			else if (bloodLevel <= 1)
			{
				num = component.GetSpriteIdByName(bloodStringName + "0");
			}
			if (num != 0)
			{
				component.spriteId = num;
			}
			AutoDestroyObject component2 = gameObject.GetComponent<AutoDestroyObject>();
			component2.ResetDestroyTimer();
		}
	}

	private void stopBlades()
	{
		GetComponentInChildren<AutoRotateScript>().RotateFlag = false;
		AutoShakeScript[] componentsInChildren = GetComponentsInChildren<AutoShakeScript>();
		AutoShakeScript[] array = componentsInChildren;
		foreach (AutoShakeScript autoShakeScript in array)
		{
			autoShakeScript.shakeFlag = false;
		}
		GetComponent<AudioRepeatScript>().StopLoop();
		if (offSound != null && !firstGrab)
		{
			GHTool.PlaySound(offSound, base.transform.position);
		}
	}

	private void startBlades()
	{
		GetComponentInChildren<AutoRotateScript>().RotateFlag = true;
		AutoShakeScript[] componentsInChildren = GetComponentsInChildren<AutoShakeScript>();
		AutoShakeScript[] array = componentsInChildren;
		foreach (AutoShakeScript autoShakeScript in array)
		{
			autoShakeScript.shakeFlag = true;
		}
		GetComponent<AudioRepeatScript>().StartLoop();
	}

	private IEnumerator revUpEnum(float revTime)
	{
		yield return new WaitForSeconds(revTime);
		isRevvedUp = true;
	}

	private IEnumerator revDownEnum(float revTime)
	{
		yield return new WaitForSeconds(revTime);
		if (restarted)
		{
			restarted = false;
			yield break;
		}
		isRevvedUp = false;
		firstGrab = true;
		if (offSound != null)
		{
			GHTool.PlaySound(offSound);
		}
		stopBlades();
	}
}
