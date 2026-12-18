using System.Collections;
using UnityEngine;

public class PumpkinBGEWeaponScript : SlashWeaponScript
{
	public bool randomSwings;

	public static bool flip = true;

	private int jabCount;

	protected int gloveNumber;

	public AudioClip[] swingOut;

	public AudioClip[] theBigSound;

	public AudioClip[] boneClatter;

	public GameObject[] GloveGO;

	public GameObject HandleGO;

	public GameObject newPumpkinExplosion;

	public GameObject[] pumpkinRemains;

	public Transform[] Gloves;

	public Transform Trigger;

	public Transform Tip;

	public Transform Handle;

	public float tweenTime = 0.125f;

	public float backTweenMulti = 4f;

	public float BetweenTween = 0.2f;

	protected Transform bossHead;

	protected Transform BGETran;

	protected BossScript boss;

	protected CapsuleCollider TriggerCollider;

	protected Transform[] AllBones;

	protected Transform[] SortedBones;

	protected bool isPunching;

	protected bool hasHit;

	protected bool theBigOne;

	private bool flipped;

	public GameObject[] knockOutOfBoss;

	protected override void Start()
	{
		base.Start();
		bossHead = PlayScene.instance.GetBossHeadTransform();
		BGETran = base.gameObject.transform;
		isPunching = false;
		hasHit = false;
		theBigOne = false;
		TriggerCollider = GetComponent<CapsuleCollider>();
		if (base.weaponLevelInInt == 0)
		{
			BetweenTween *= 2f;
		}
		AllBones = GetComponentsInChildren<Transform>();
		SortedBones = new Transform[AllBones.Length - 10];
		for (int i = 1; i < AllBones.Length; i++)
		{
			if (!(AllBones[i] == Trigger) && !(AllBones[i] == Tip) && !(AllBones[i] == Handle) && !(AllBones[i] == Gloves[0]) && !(AllBones[i] == Gloves[1]) && !(AllBones[i] == Gloves[2]) && !(AllBones[i] == Gloves[3]) && !(AllBones[i] == Gloves[4]) && !(AllBones[i] == Gloves[5]))
			{
				string text = AllBones[i].name.Substring(5);
				text = text.Remove(text.IndexOf('P'));
				int num = int.Parse(text);
				SortedBones[num - 1] = AllBones[i];
			}
		}
		for (int j = 1; j < 6; j++)
		{
			GloveGO[j].SetActive(value: false);
		}
		TriggerCollider.direction = 1;
		TriggerCollider.height = 0.32f;
		TriggerCollider.radius = 0.13f;
		StartCoroutine("DelayShowShort", 0.1f);
	}

	protected override void OnTriggerEnter(Collider icollider)
	{
		if (!isPunching || hasHit || explosionPSOnBossPrefab == null || !(icollider.tag == GHConst.TAG_BODY_PART) || !(bossHead != null))
		{
			return;
		}
		SendBossDamage(icollider);
		Vector3 position = Tip.position;
		if (explosionPSInFrontOfBoss)
		{
			position.z = -0.7f;
		}
		PlayScene.instance.InstantiateManagedGO(explosionPSOnBossPrefab[base.weaponLevelInInt], position, Quaternion.identity);
		if (pumpkinRemains != null && jabCount % 2 == 0 && Random.value <= 0.5f)
		{
			float randomScale = 1f;
			float randomPos = 0.1f;
			if (base.collider.gameObject.name == "head")
			{
				ShowFruitRemains(pumpkinRemains, icollider.gameObject.transform.position, icollider.gameObject, randomScale, randomPos);
			}
			else
			{
				randomScale = 0.5f;
				randomPos = 0.05f;
				ShowFruitRemains(pumpkinRemains, icollider.gameObject.transform.position, icollider.gameObject, randomScale, randomPos);
			}
		}
		Vector3 normalized = (bossHead.position - BGETran.position).normalized;
		if (theBigOne)
		{
			BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
			if (currentBoss != null && Random.value < 0.13f)
			{
				currentBoss.PlayDizzyAction();
			}
			normalized.y += 1f;
			if (GameModel.IsRatedR() && !currentBoss.IsBossDead())
			{
				if (Random.value >= 0.9f)
				{
					if (Random.value <= 0.8f)
					{
						PlayScene.instance.GetBoss().KnockOutOfBoss(knockOutOfBoss[0]);
					}
					else
					{
						BS.SeverBossLimb(BodyPartType.Head);
						StartCoroutine(PutHeadBack());
					}
				}
				icollider.gameObject.rigidbody.AddForce(normalized * 5000f);
			}
			else
			{
				icollider.gameObject.rigidbody.AddForce(normalized * 15000f);
			}
			icollider.gameObject.rigidbody.AddTorque(Vector3.back * 10f);
		}
		else
		{
			GHTool.PlaySound(explosionSounds, Tip.position);
			icollider.gameObject.rigidbody.AddForce(normalized * 5000f);
		}
		hasHit = true;
		jabCount++;
	}

	protected IEnumerator PutHeadBack()
	{
		yield return new WaitForSeconds(1f);
		BS.AttachBossLimbs();
	}

	protected override void Update()
	{
		base.Update();
		if (TriggerCollider != null && Gloves[gloveNumber] != null)
		{
			TriggerCollider.center = Gloves[gloveNumber].localPosition;
		}
		if (bossHead == null || boss == null)
		{
			boss = PlayScene.instance.GetBoss();
			if (boss != null)
			{
				bossHead = boss.head.transform;
			}
		}
	}

	public void MoveAndLook(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos)
	{
		if (bossHead == null)
		{
			return;
		}
		Vector3 forward = bossHead.position - BGETran.position;
		if (flip)
		{
			base.transform.rotation = Quaternion.identity;
			if (forward.x > 0f)
			{
				flipped = true;
			}
			else
			{
				flipped = false;
			}
			flip = false;
			Vector3 localScale = HandleGO.transform.localScale;
			Vector3 localPosition = HandleGO.transform.localPosition;
			for (int i = 0; i < 6; i++)
			{
				Vector3 localScale2 = GloveGO[i].transform.localScale;
				Vector3 localPosition2 = GloveGO[i].transform.localPosition;
				if (flipped)
				{
					if (localScale2.x > 0f)
					{
						localScale2.x *= -1f;
					}
					if (localScale.x > 0f)
					{
						localScale.x *= -1f;
					}
					localPosition2.x = 0.023f;
					localPosition.x = 0.073f;
				}
				else
				{
					if (localScale2.x < 0f)
					{
						localScale2.x *= -1f;
					}
					if (localScale.x < 0f)
					{
						localScale.x *= -1f;
					}
					localPosition2.x = 0.046f;
					localPosition.x = 0f;
				}
				GloveGO[i].transform.localPosition = localPosition2;
				GloveGO[i].transform.localScale = localScale2;
			}
			HandleGO.transform.localPosition = localPosition;
			HandleGO.transform.localScale = localScale;
		}
		Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		base.transform.rotation = rotation;
		Vector3 to = iEndedPos;
		to.x += forward.normalized.x * 0.21f;
		to.y += forward.normalized.y * 0.21f;
		to.z = -0.54f;
		base.gameObject.transform.position = Vector3.Lerp(base.gameObject.transform.position, to, 0.5f);
	}

	public void RotAndPosBones(Transform iBone, Vector3 iLocAng, float iAddPos)
	{
		Vector3 localPosition = iBone.localPosition;
		localPosition.y += iAddPos;
		GHTool.MoveTo(iBone.gameObject, localPosition, tweenTime);
		Quaternion identity = Quaternion.identity;
		identity.eulerAngles = iLocAng;
		GHTool.RotateTo(iBone.gameObject, identity.eulerAngles, tweenTime);
	}

	private IEnumerator DelayShowShort(float sleep)
	{
		yield return new WaitForSeconds(sleep);
		hasHit = true;
		isPunching = false;
		Vector3 TopLocAng = new Vector3(0f, 0f, 80f);
		Vector3 BottomLocAng = new Vector3(0f, 0f, -80f);
		float addY = -0.03f;
		for (int i = 0; i < SortedBones.Length; i++)
		{
			if (i % 2 == 0)
			{
				RotAndPosBones(SortedBones[i], TopLocAng, addY * (float)(i + 1));
			}
			else
			{
				RotAndPosBones(SortedBones[i], BottomLocAng, addY * (float)i);
			}
		}
		if (theBigOne)
		{
			GloveGO[5].SetActive(value: false);
			GloveGO[0].SetActive(value: true);
			gloveNumber = 0;
		}
		Vector3 GloveLocPos = Gloves[gloveNumber].localPosition;
		GloveLocPos.y += addY * 18f;
		GHTool.MoveTo(Gloves[gloveNumber].gameObject, GloveLocPos, tweenTime);
		Vector3 TriggerLocPos = Trigger.localPosition;
		TriggerLocPos.y -= addY;
		GHTool.MoveTo(Trigger.gameObject, TriggerLocPos, tweenTime / 2f);
		StartCoroutine("DelayShowLong", tweenTime + BetweenTween / 2f);
	}

	private IEnumerator DelayShowLong(float sleep)
	{
		yield return new WaitForSeconds(sleep);
		hasHit = false;
		isPunching = true;
		base.gameObject.collider.enabled = false;
		base.gameObject.collider.enabled = true;
		Vector3 TopLocAng = new Vector3(0f, 0f, 30f);
		Vector3 BottomLocAng = new Vector3(0f, 0f, -30f);
		float addY = 0.03f;
		for (int i = 0; i < SortedBones.Length; i++)
		{
			if (i % 2 == 0)
			{
				RotAndPosBones(SortedBones[i], TopLocAng, addY * (float)(i + 1));
			}
			else
			{
				RotAndPosBones(SortedBones[i], BottomLocAng, addY * (float)i);
			}
		}
		Vector3 GloveLocPos = Gloves[gloveNumber].localPosition;
		GloveLocPos.y += addY * 18f;
		GHTool.MoveTo(Gloves[gloveNumber].gameObject, GloveLocPos, tweenTime);
		changeGlove();
		if (jabCount >= 10)
		{
			theBigOne = true;
			jabCount = 0;
		}
		else
		{
			theBigOne = false;
		}
		if (theBigOne)
		{
			Vector3 animationPos = Tip.position;
			if (explosionPSInFrontOfBoss)
			{
				animationPos.z = -0.7f;
			}
			PlayScene.instance.InstantiateManagedGO(newPumpkinExplosion, animationPos, Quaternion.identity);
			GHTool.PlaySound(theBigSound, Tip.position);
		}
		Vector3 TriggerLocPos = Trigger.localPosition;
		TriggerLocPos.y -= addY;
		GHTool.MoveTo(Trigger.gameObject, TriggerLocPos, tweenTime / 2f);
		GHTool.PlaySound(swingOut, Tip.position);
		GHTool.PlaySound(boneClatter, Tip.position);
		if (theBigOne)
		{
			StartCoroutine("DelayShowShort", tweenTime + BetweenTween * 3f);
		}
		else
		{
			StartCoroutine("DelayShowShort", tweenTime + BetweenTween);
		}
	}

	protected void changeGlove()
	{
		Vector3 localPosition = new Vector3(0.04118156f, 0f, 0f);
		switch (jabCount)
		{
		case 2:
			GloveGO[0].SetActive(value: false);
			GloveGO[1].SetActive(value: true);
			gloveNumber = 1;
			TriggerCollider.direction = 1;
			TriggerCollider.height = 0.29f;
			TriggerCollider.radius = 0.13f;
			localPosition.y = 0.9846351f;
			Tip.localPosition = localPosition;
			break;
		case 4:
			GloveGO[1].SetActive(value: false);
			GloveGO[2].SetActive(value: true);
			gloveNumber = 2;
			TriggerCollider.direction = 1;
			TriggerCollider.height = 0f;
			TriggerCollider.radius = 0.12f;
			localPosition.y = 0.9135562f;
			Tip.localPosition = localPosition;
			break;
		case 6:
			GloveGO[2].SetActive(value: false);
			GloveGO[3].SetActive(value: true);
			gloveNumber = 3;
			TriggerCollider.direction = 0;
			TriggerCollider.height = 0.23f;
			TriggerCollider.radius = 0.063f;
			localPosition.y = 0.8366919f;
			Tip.localPosition = localPosition;
			break;
		case 8:
			GloveGO[3].SetActive(value: false);
			GloveGO[4].SetActive(value: true);
			gloveNumber = 4;
			TriggerCollider.direction = 0;
			TriggerCollider.height = 0.23f;
			TriggerCollider.radius = 0.04f;
			localPosition.y = 0.793714f;
			Tip.localPosition = localPosition;
			break;
		case 10:
			GloveGO[4].SetActive(value: false);
			GloveGO[5].SetActive(value: true);
			gloveNumber = 5;
			TriggerCollider.direction = 1;
			TriggerCollider.height = 0.32f;
			TriggerCollider.radius = 0.13f;
			localPosition.y = 1.008603f;
			Tip.localPosition = localPosition;
			break;
		case 3:
		case 5:
		case 7:
		case 9:
			break;
		}
	}

	public bool isBGEPunching()
	{
		return isPunching;
	}

	protected virtual void ShowFruitRemains(GameObject[] iRemains, Vector3 iPos, GameObject iObjectToAttach, float randomScale, float randomPos)
	{
		if (iRemains != null && iRemains.Length != 0)
		{
			Vector3 position = new Vector3(Random.Range(iPos.x - randomPos, iPos.x + randomPos), Random.Range(iPos.y - randomPos, iPos.y + randomPos), -0.756f);
			int num = (int)((float)iRemains.Length * Random.value);
			GameObject gameObject = Object.Instantiate(iRemains[num], position, Quaternion.identity) as GameObject;
			if (gameObject != null)
			{
				float angle = Random.value * 360f;
				gameObject.transform.Rotate(Vector3.forward, angle);
				gameObject.transform.parent = iObjectToAttach.transform;
			}
		}
	}
}
