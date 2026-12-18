using System;
using System.Collections;
using UnityEngine;

public class MenorahWeaponScript : CrowbarMeleeWeaponScript
{
	public GameObject bloodPrefab;

	public GameObject fireExplosionPrefab;

	private int bloodLevel;

	protected int hitCount;

	public string bloodStringName;

	public float hangTime;

	public float startHangTime;

	public AudioClip fireHitSound;

	public float maxMoveToCharge = 0.5f;

	protected Vector3 lastPos = GHConst.POS_OFF_SCREEN;

	public float[] burnCoolDownTime = new float[2] { 1f, 1f };

	protected float burnCoolDownTimer;

	protected float betweenSoundsTimer;

	public float betweenSoundsTime = 1f;

	public GameObject flame1;

	public GameObject flame2;

	public GameObject flame3;

	public GameObject flame4;

	public GameObject flame5;

	public GameObject flame6;

	public GameObject flame7;

	public GameObject flame8;

	public GameObject flameMain;

	public AudioClip riseToHeavenSound;

	protected bool isHolding;

	protected int collisionCounter;

	protected override void Start()
	{
		base.Start();
		hangTime = 0f;
		startHangTime = 0f;
		SpinningTorchFlameScript[] componentsInChildren = base.gameObject.GetComponentsInChildren<SpinningTorchFlameScript>();
		SpinningTorchFlameScript[] array = componentsInChildren;
		foreach (SpinningTorchFlameScript spinningTorchFlameScript in array)
		{
			spinningTorchFlameScript.flameTriggerDelegate = (SpinningTorchFlameScript.FlameTriggerDelegate)Delegate.Combine(spinningTorchFlameScript.flameTriggerDelegate, new SpinningTorchFlameScript.FlameTriggerDelegate(FlameTriggerHelper));
		}
	}

	protected override void Update()
	{
		base.Update();
		burnCoolDownTimer -= Time.deltaTime;
		betweenSoundsTimer -= Time.deltaTime;
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (hasCollidedBoss || !isHolding)
		{
			return;
		}
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (!(sqrMagnitude >= hitBossVelocitySquare) || !(collision.gameObject.tag == "BodyPart"))
		{
			return;
		}
		hasCollidedBoss = true;
		if (collisionCounter != 8)
		{
			collisionCounter++;
		}
		switch (collisionCounter)
		{
		case 1:
		{
			flame1.SetActive(value: true);
			SpinningTorchFlameScript component8 = flame1.GetComponent<SpinningTorchFlameScript>();
			component8.flameTriggerDelegate = (SpinningTorchFlameScript.FlameTriggerDelegate)Delegate.Combine(component8.flameTriggerDelegate, new SpinningTorchFlameScript.FlameTriggerDelegate(FlameTriggerHelper));
			break;
		}
		case 2:
		{
			flame2.SetActive(value: true);
			SpinningTorchFlameScript component7 = flame2.GetComponent<SpinningTorchFlameScript>();
			component7.flameTriggerDelegate = (SpinningTorchFlameScript.FlameTriggerDelegate)Delegate.Combine(component7.flameTriggerDelegate, new SpinningTorchFlameScript.FlameTriggerDelegate(FlameTriggerHelper));
			break;
		}
		case 3:
		{
			flame3.SetActive(value: true);
			SpinningTorchFlameScript component6 = flame3.GetComponent<SpinningTorchFlameScript>();
			component6.flameTriggerDelegate = (SpinningTorchFlameScript.FlameTriggerDelegate)Delegate.Combine(component6.flameTriggerDelegate, new SpinningTorchFlameScript.FlameTriggerDelegate(FlameTriggerHelper));
			break;
		}
		case 4:
		{
			flame4.SetActive(value: true);
			SpinningTorchFlameScript component5 = flame4.GetComponent<SpinningTorchFlameScript>();
			component5.flameTriggerDelegate = (SpinningTorchFlameScript.FlameTriggerDelegate)Delegate.Combine(component5.flameTriggerDelegate, new SpinningTorchFlameScript.FlameTriggerDelegate(FlameTriggerHelper));
			break;
		}
		case 5:
		{
			flame5.SetActive(value: true);
			SpinningTorchFlameScript component4 = flame5.GetComponent<SpinningTorchFlameScript>();
			component4.flameTriggerDelegate = (SpinningTorchFlameScript.FlameTriggerDelegate)Delegate.Combine(component4.flameTriggerDelegate, new SpinningTorchFlameScript.FlameTriggerDelegate(FlameTriggerHelper));
			break;
		}
		case 6:
		{
			flame6.SetActive(value: true);
			SpinningTorchFlameScript component3 = flame6.GetComponent<SpinningTorchFlameScript>();
			component3.flameTriggerDelegate = (SpinningTorchFlameScript.FlameTriggerDelegate)Delegate.Combine(component3.flameTriggerDelegate, new SpinningTorchFlameScript.FlameTriggerDelegate(FlameTriggerHelper));
			break;
		}
		case 7:
		{
			flame7.SetActive(value: true);
			SpinningTorchFlameScript component2 = flame7.GetComponent<SpinningTorchFlameScript>();
			component2.flameTriggerDelegate = (SpinningTorchFlameScript.FlameTriggerDelegate)Delegate.Combine(component2.flameTriggerDelegate, new SpinningTorchFlameScript.FlameTriggerDelegate(FlameTriggerHelper));
			break;
		}
		case 8:
		{
			flame8.SetActive(value: true);
			SpinningTorchFlameScript component = flame8.GetComponent<SpinningTorchFlameScript>();
			component.flameTriggerDelegate = (SpinningTorchFlameScript.FlameTriggerDelegate)Delegate.Combine(component.flameTriggerDelegate, new SpinningTorchFlameScript.FlameTriggerDelegate(FlameTriggerHelper));
			break;
		}
		}
		StopCoroutine("RunHitCoolDownTimer");
		StartCoroutine("RunHitCoolDownTimer");
		if (GameModel.IsRatedR() && !PlayScene.instance.GetBoss().IsBossDead())
		{
			PlayScene.instance.mainCameraScript.AddScreenBlood();
		}
		bool flag = true;
		Vector3 zero = Vector3.zero;
		ContactPoint[] contacts = collision.contacts;
		for (int i = 0; i < contacts.Length; i++)
		{
			ContactPoint contactPoint = contacts[i];
			if (contactPoint.thisCollider.name == "NoCut")
			{
				flag = false;
			}
			else
			{
				zero = contactPoint.point;
			}
		}
		if (flag)
		{
			SendBossMeleeDamage(collision, dragScript.isBeingDragged);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, collision.transform.position);
			hitCount++;
			int num = (int)(UnityEngine.Random.value * 100f);
			if (hitCount == 3)
			{
				hitCount = 0;
			}
			else if ((hitCount != 2 || num >= 30) && hitCount == 1 && num >= 10)
			{
			}
		}
	}

	protected virtual void FlameTriggerHelper(Collider iCollider)
	{
		if (!(iCollider.gameObject.tag == GHConst.TAG_BODY_PART))
		{
			return;
		}
		if (startHangTime == 0f)
		{
			startHangTime = Time.time;
		}
		hangTime += Time.time - startHangTime;
		startHangTime = Time.time;
		if (hangTime >= 10f && GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective58).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective58);
		}
		if (burnCoolDownTimer <= 0f)
		{
			SendBossDamage(iCollider.gameObject.GetComponent<BodyPart>());
			burnCoolDownTimer = burnCoolDownTime[base.weaponLevelInInt];
			if (fireExplosionPrefab != null)
			{
				DoExplosion(fireExplosionPrefab, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
				GHTool.PlaySound(fireHitSound, base.transform.position);
			}
		}
	}

	protected virtual void AddBlood()
	{
		Transform transform = base.gameObject.transform.FindChild("Blood");
		GameObject gameObject;
		if (transform == null)
		{
			gameObject = UnityEngine.Object.Instantiate(bloodPrefab) as GameObject;
			gameObject.name = "Blood";
			gameObject.transform.parent = base.gameObject.transform;
			Vector3 zero = Vector3.zero;
			zero.z = -0.1f;
			gameObject.transform.localPosition = zero;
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
			num = component.GetSpriteIdByName(bloodStringName + "3");
		}
		else if (bloodLevel == 2)
		{
			num = component.GetSpriteIdByName(bloodStringName + "2");
		}
		else if (bloodLevel <= 1)
		{
			num = component.GetSpriteIdByName(bloodStringName + "1");
		}
		if (num != 0)
		{
			component.spriteId = num;
		}
		AutoDestroyObject component2 = gameObject.GetComponent<AutoDestroyObject>();
		component2.ResetDestroyTimer();
	}

	protected override void OnDragBegin()
	{
		isHolding = true;
		base.OnDragBegin();
		flameMain.SetActive(value: true);
		SpinningTorchFlameScript component = flameMain.GetComponent<SpinningTorchFlameScript>();
		component.flameTriggerDelegate = (SpinningTorchFlameScript.FlameTriggerDelegate)Delegate.Combine(component.flameTriggerDelegate, new SpinningTorchFlameScript.FlameTriggerDelegate(FlameTriggerHelper));
	}

	protected override void OnDragMoved()
	{
		float f = (velocity = (lastX - base.transform.position.x) / Time.deltaTime);
		if (velocity > MAX_ANGLE)
		{
			velocity = MAX_ANGLE;
		}
		else if (velocity < 0f - MAX_ANGLE)
		{
			velocity = 0f - MAX_ANGLE;
		}
		if (Mathf.Abs(f) > MIN_VELOCITY_TO_FLIP)
		{
			lastX = base.transform.position.x;
			base.transform.Rotate(new Vector3(0f, 0f, 1f), velocity);
		}
		lastPos = base.transform.position;
	}

	protected override void OnDragEnd()
	{
		isHolding = false;
		StartCoroutine(switchOffFlame());
		base.OnDragEnd();
	}

	public override void DestroyWeapon()
	{
		if (!isDestroied)
		{
			StartCoroutine(riseToTheSky());
		}
	}

	private IEnumerator riseToTheSky()
	{
		base.gameObject.rigidbody.useGravity = false;
		if (riseToHeavenSound != null)
		{
			GHTool.PlaySound(riseToHeavenSound, base.transform.position);
		}
		if (destroyPSPrefab != null)
		{
			PlayScene.instance.InstantiateManagedGO(destroyPSPrefab, base.gameObject.transform.position, Quaternion.identity);
		}
		yield return new WaitForSeconds(0.5f);
		Vector3 temp = theTransform.position;
		for (float i = theTransform.position.y; i < PlayScene.instance.getStageRoofY(); i += 0.05f)
		{
			temp.y = i;
			yield return new WaitForSeconds(0.03f);
			theTransform.position = temp;
		}
		isDestroied = true;
		UnityEngine.Object.Destroy(base.gameObject);
	}

	private IEnumerator switchOffFlame()
	{
		yield return new WaitForSeconds(1f);
		GameObject[] flameArray = new GameObject[9] { flame8, flame7, flame6, flame5, flame4, flame3, flame2, flame1, flameMain };
		for (int i = 0; i < flameArray.Length; i++)
		{
			if (flameArray[i].activeSelf && !isHolding)
			{
				yield return new WaitForSeconds(0.3f);
				flameArray[i].SetActive(value: false);
				collisionCounter--;
			}
		}
	}
}
