using System.Collections;
using UnityEngine;

public class HalloweenSkullWeaponScript : MeleeWeaponScript
{
	public WeaponID[] AcceptedWeaponIDs;

	public GameObject jawJoint;

	private int zOpen = 40;

	private int zOpenLittle = 10;

	public Transform mouth;

	private BossScript boss;

	public float[] betweenStep;

	public float stepAmount = 1.25f;

	public int numOfStepsMin = 10;

	public int numOfStepsMax = 20;

	private int numOfSteps;

	private int currentStep;

	private bool dirRight;

	private float lastPosX;

	public float[] eatTime;

	private bool isEating;

	private bool canEatBoss;

	public AudioClip eatItemSound;

	public AudioClip growSound;

	public AudioClip blowUpSound;

	public AudioClip monsterSound;

	public int eatCount;

	public GameObject eyeFire;

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		base.transform.rotation = Quaternion.identity;
		boss = PlayScene.instance.GetCurrentBoss();
		numOfSteps = Random.Range(numOfStepsMin, numOfStepsMax);
		StartCoroutine(WalkAround());
	}

	protected IEnumerator WalkAround()
	{
		while (true)
		{
			yield return new WaitForSeconds(betweenStep[base.weaponLevelInInt]);
			if ((double)Mathf.Abs(lastPosX - base.transform.position.x) < 0.001)
			{
				currentStep = numOfSteps;
			}
			lastPosX = base.transform.position.x;
			if (currentStep >= numOfSteps && !isEating)
			{
				SwitchDirection();
				currentStep = 0;
				numOfSteps = Random.Range(numOfStepsMin, numOfStepsMax);
			}
			yield return new WaitForSeconds(betweenStep[base.weaponLevelInInt] / 2f);
			float push = stepAmount;
			if (!dirRight)
			{
				push *= -1f;
			}
			base.transform.rigidbody.velocity = new Vector3(push, Mathf.Abs(push), 0f);
			currentStep++;
		}
	}

	protected void SwitchDirection()
	{
		Vector3 localScale = base.transform.localScale;
		localScale.x *= -1f;
		base.transform.localScale = localScale;
		dirRight = !dirRight;
	}

	protected void OpenMouth(int degree)
	{
		Quaternion identity = Quaternion.identity;
		if (!dirRight)
		{
			identity.eulerAngles = new Vector3(0f, 0f, degree);
			jawJoint.transform.rotation = identity;
			return;
		}
		SwitchDirection();
		identity.eulerAngles = new Vector3(0f, 0f, degree);
		jawJoint.transform.rotation = identity;
		SwitchDirection();
	}

	protected void CloseMouth()
	{
		Quaternion identity = Quaternion.identity;
		if (!dirRight)
		{
			jawJoint.transform.rotation = identity;
			return;
		}
		SwitchDirection();
		jawJoint.transform.rotation = identity;
		SwitchDirection();
	}

	private IEnumerator EatItemEnum(WeaponScript iWeaponScript)
	{
		isEating = true;
		bool canEat = false;
		for (int i = 0; i < AcceptedWeaponIDs.Length; i++)
		{
			if (iWeaponScript.weaponID == AcceptedWeaponIDs[i])
			{
				canEat = true;
			}
		}
		if (canEat && iWeaponScript != null)
		{
			GHTool.MoveTo(iWeaponScript.gameObject, mouth.position, eatTime[base.weaponLevelInInt]);
			GHTool.ScaleTo(iWeaponScript.gameObject, Vector3.zero, eatTime[base.weaponLevelInInt]);
			OpenMouth(zOpen);
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.75f);
			GHTool.PlaySound(eatItemSound, base.transform.position);
			CloseMouth();
			if (iWeaponScript != null)
			{
				iWeaponScript.DestroyWeapon();
			}
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.5f);
			OpenMouth(zOpenLittle);
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.5f);
			GHTool.PlaySound(eatItemSound, base.transform.position);
			CloseMouth();
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.5f);
			OpenMouth(zOpenLittle);
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.5f);
			CloseMouth();
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.5f);
			OpenMouth(zOpenLittle);
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.5f);
			GHTool.PlaySound(eatItemSound, base.transform.position);
			CloseMouth();
			eatCount++;
			Grow();
		}
		isEating = false;
	}

	private IEnumerator EatBossEnum(BodyPartType iLimb)
	{
		isEating = true;
		if (boss != null)
		{
			OpenMouth(zOpen);
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.5f);
			GHTool.PlaySound(eatItemSound, base.transform.position);
			CloseMouth();
			if (GameModel.isRatedR && !boss.IsLimbSevered(iLimb))
			{
				boss.SeverBossLimb(iLimb);
			}
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.5f);
			OpenMouth(zOpenLittle);
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.5f);
			GHTool.PlaySound(eatItemSound, base.transform.position);
			CloseMouth();
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.5f);
			OpenMouth(zOpenLittle);
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.5f);
			CloseMouth();
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.5f);
			OpenMouth(zOpenLittle);
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.5f);
			GHTool.PlaySound(eatItemSound, base.transform.position);
			CloseMouth();
		}
		isEating = false;
	}

	private IEnumerator BiteBossEnum()
	{
		isEating = true;
		if (boss != null)
		{
			OpenMouth(zOpenLittle);
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.5f);
			GHTool.PlaySound(eatItemSound, base.transform.position);
			CloseMouth();
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.5f);
			OpenMouth(zOpenLittle);
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.5f);
			CloseMouth();
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.5f);
			OpenMouth(zOpenLittle);
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.5f);
			GHTool.PlaySound(eatItemSound, base.transform.position);
			CloseMouth();
			eatCount++;
			Grow();
		}
		isEating = false;
	}

	protected void OnCollisionStay(Collision iCollision)
	{
		if (iCollision.contacts.Length < 1 || !(iCollision.contacts[0].thisCollider.name == "Mouth") || isEating)
		{
			return;
		}
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (canEatBoss)
			{
				BodyPartType bodyPartType = BodyPartType.Body;
				if (iCollision.gameObject.name == "leftHand")
				{
					bodyPartType = BodyPartType.LeftHand;
				}
				if (iCollision.gameObject.name == "leftFoot")
				{
					bodyPartType = BodyPartType.LeftFoot;
				}
				if (iCollision.gameObject.name == "rightHand")
				{
					bodyPartType = BodyPartType.RightHand;
				}
				if (iCollision.gameObject.name == "rightFoot")
				{
					bodyPartType = BodyPartType.RightFoot;
				}
				if (bodyPartType != BodyPartType.Body)
				{
					StartCoroutine(EatBossEnum(bodyPartType));
				}
			}
			else
			{
				StartCoroutine(BiteBossEnum());
			}
			GameObject explosionPrefabOnBoss = GetExplosionPrefabOnBoss();
			DoExplosion(explosionPrefabOnBoss, 0f, 0f, 0f, 0f, iCollision.contacts[0].point);
			SendBossDamage(iCollision);
		}
		else if ((bool)iCollision.gameObject.GetComponent<WeaponScript>())
		{
			StartCoroutine(EatItemEnum(iCollision.gameObject.GetComponent<WeaponScript>()));
		}
	}

	protected void Grow()
	{
		if (eatCount == 20)
		{
			canEatBoss = true;
			eyeFire.SetActive(value: true);
			GHTool.PlaySound(monsterSound, base.transform.position);
		}
		else if (eatCount == 15)
		{
			GHTool.PlaySound(growSound, base.transform.position);
			Vector3 localScale = Vector3.one * 1.4f;
			if (dirRight)
			{
				localScale.x *= -1f;
			}
			base.transform.localScale = localScale;
		}
		else if (eatCount == 10)
		{
			GHTool.PlaySound(growSound, base.transform.position);
			Vector3 localScale2 = Vector3.one * 1f;
			if (dirRight)
			{
				localScale2.x *= -1f;
			}
			base.transform.localScale = localScale2;
		}
		else if (eatCount == 5)
		{
			GHTool.PlaySound(growSound, base.transform.position);
			Vector3 localScale3 = Vector3.one * 0.6f;
			if (dirRight)
			{
				localScale3.x *= -1f;
			}
			base.transform.localScale = localScale3;
		}
	}
}
