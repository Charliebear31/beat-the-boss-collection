using System.Collections;
using UnityEngine;

public class BGEWeaponScript : SlashWeaponScript
{
	public bool randomSwings;

	public static bool flip = true;

	private int jabCount;

	public AudioClip[] swingOut;

	public AudioClip[] theBigSound;

	public GameObject GloveGO;

	public GameObject HandleGO;

	public Transform Glove;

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
		SortedBones = new Transform[AllBones.Length - 5];
		for (int i = 1; i < AllBones.Length; i++)
		{
			if (!(AllBones[i] == Glove) && !(AllBones[i] == Trigger) && !(AllBones[i] == Tip) && !(AllBones[i] == Handle))
			{
				string text = AllBones[i].name.Substring(5);
				text = text.Remove(text.IndexOf('P'));
				int num = int.Parse(text);
				SortedBones[num - 1] = AllBones[i];
			}
		}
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
		Vector3 normalized = (bossHead.position - BGETran.position).normalized;
		if (theBigOne)
		{
			BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
			if (currentBoss != null && Random.value < 0.13f)
			{
				currentBoss.PlayDizzyAction();
			}
			GHTool.PlaySound(theBigSound, Tip.position);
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
	}

	protected IEnumerator PutHeadBack()
	{
		yield return new WaitForSeconds(1f);
		BS.AttachBossLimbs();
	}

	protected override void Update()
	{
		base.Update();
		if (TriggerCollider != null && Glove != null)
		{
			TriggerCollider.center = Glove.localPosition;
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
			Vector3 localScale = GloveGO.transform.localScale;
			Vector3 localScale2 = HandleGO.transform.localScale;
			Vector3 localPosition = GloveGO.transform.localPosition;
			Vector3 localPosition2 = HandleGO.transform.localPosition;
			if (flipped)
			{
				if (localScale.x > 0f)
				{
					localScale.x *= -1f;
				}
				if (localScale2.x > 0f)
				{
					localScale2.x *= -1f;
				}
				localPosition.x = 0.023f;
				localPosition2.x = 0.073f;
			}
			else
			{
				if (localScale.x < 0f)
				{
					localScale.x *= -1f;
				}
				if (localScale2.x < 0f)
				{
					localScale2.x *= -1f;
				}
				localPosition.x = 0.046f;
				localPosition2.x = 0f;
			}
			GloveGO.transform.localPosition = localPosition;
			HandleGO.transform.localPosition = localPosition2;
			GloveGO.transform.localScale = localScale;
			HandleGO.transform.localScale = localScale2;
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
		Vector3 GloveLocPos = Glove.localPosition;
		GloveLocPos.y += addY * 21f;
		GHTool.MoveTo(Glove.gameObject, GloveLocPos, tweenTime);
		if (theBigOne)
		{
			Vector3 reset = Vector3.one;
			if (flipped)
			{
				reset.x = -1f;
			}
			GHTool.ScaleTo(GloveGO, reset, tweenTime);
		}
		Vector3 TriggerLocPos = Trigger.localPosition;
		TriggerLocPos.y -= addY;
		GHTool.MoveTo(Trigger.gameObject, TriggerLocPos, tweenTime / 2f);
		if (jabCount >= 3)
		{
			if (base.weaponLevelInInt == 1 && Random.value > 0.8f)
			{
				theBigOne = true;
				jabCount = 0;
			}
			else if (Random.value > 0.95f)
			{
				theBigOne = true;
				jabCount = 0;
			}
			else
			{
				theBigOne = false;
			}
		}
		else
		{
			theBigOne = false;
		}
		if (jabCount < 3 || !theBigOne || (double)Random.value > 0.5)
		{
			jabCount++;
			StartCoroutine("DelayShowLong", tweenTime + BetweenTween / 2f);
		}
		else
		{
			StartCoroutine("DelayShowLong", tweenTime + BetweenTween * 3f);
		}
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
		Vector3 GloveLocPos = Glove.localPosition;
		GloveLocPos.y += addY * 21f;
		GHTool.MoveTo(Glove.gameObject, GloveLocPos, tweenTime);
		if (theBigOne)
		{
			Vector3 scaleUp = Vector3.one * 2f;
			if (flipped)
			{
				scaleUp.x *= -1f;
			}
			GHTool.ScaleTo(GloveGO, scaleUp, tweenTime);
		}
		Vector3 TriggerLocPos = Trigger.localPosition;
		TriggerLocPos.y -= addY;
		GHTool.MoveTo(Trigger.gameObject, TriggerLocPos, tweenTime / 2f);
		GHTool.PlaySound(swingOut, Tip.position);
		if (theBigOne)
		{
			StartCoroutine("DelayShowShort", tweenTime + BetweenTween * 3f);
		}
		else
		{
			StartCoroutine("DelayShowShort", tweenTime + BetweenTween);
		}
	}

	public bool isBGEPunching()
	{
		return isPunching;
	}
}
