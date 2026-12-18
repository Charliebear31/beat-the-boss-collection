using System;
using System.Collections;
using UnityEngine;

public class FishMarketStageScript : StageScript
{
	private enum Hand
	{
		left,
		right
	}

	public GameObject[] attackObjects;

	public float minTimeBetweenBossAttacks = 20f;

	public float maxTimeBetweenBossAttacks = 40f;

	public float chanceToUseBothHands = 0.2f;

	protected BossScript boss;

	protected Transform bossBodyT;

	protected Transform bossLeftHandT;

	protected Transform bossRightHandT;

	protected Transform[] weaponT;

	protected bool hopping;

	protected bool bossIsDead;

	public GameObject bg1GO;

	public GameObject bg2GO;

	public GameObject bg3GO;

	public GameObject leftPillarPartGO;

	private Vector3 STAGE_POS = new Vector3(0f, -0.1446f, 0f);

	private Vector3 BG1_POS = new Vector3(0f, -0.533318f, 0f);

	private Vector3 BG2_POS = new Vector3(0f, 0.8545833f, 0f);

	private Vector3 BG3_POS = new Vector3(0f, 0.1174978f, 0f);

	private Vector3 BG3_SCALE = new Vector3(1f, 4.5f, 1f);

	private Vector3 LEFT_PILLAR_PART = new Vector3(-1.444271f, 0.2450047f, 1.8f);

	public bool hitBackToBack { get; private set; }

	public bool addFlames { get; private set; }

	protected override void Start()
	{
		base.Start();
		addFlames = false;
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			base.gameObject.transform.localPosition = STAGE_POS;
			bg1GO.transform.localPosition = BG1_POS;
			bg2GO.transform.localPosition = BG2_POS;
			bg3GO.transform.localPosition = BG3_POS;
			bg3GO.transform.localScale = BG3_SCALE;
			leftPillarPartGO.transform.localPosition = LEFT_PILLAR_PART;
		}
		boss = PlayScene.instance.GetBoss();
		if (boss != null)
		{
			BossScript bossScript = boss;
			bossScript.hoppingLandedDelegate = (BossScript.HoppingLandedDelegate)Delegate.Combine(bossScript.hoppingLandedDelegate, new BossScript.HoppingLandedDelegate(HoppingLandedHandler));
		}
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
		BossScript.bossWokeUpDelegate = (BossScript.BossWokeUpDelegate)Delegate.Combine(BossScript.bossWokeUpDelegate, new BossScript.BossWokeUpDelegate(bossWokeUpHandler));
		if (attackObjects.Length > 0)
		{
			weaponT = new Transform[attackObjects.Length];
		}
		for (int i = 0; i < attackObjects.Length; i++)
		{
			weaponT[i] = attackObjects[i].transform;
		}
		StartCoroutine(startBossAttack());
	}

	protected void bossDeathHandler(bool iIsDramaticKill, BossID iBossID, WeaponID iWeaponID, BodyPart iBodyPart)
	{
		bossIsDead = true;
	}

	protected void bossWokeUpHandler(BossID iBossID)
	{
		bossIsDead = false;
	}

	protected void HoppingLandedHandler(BodyPart iBodyPart)
	{
	}

	private IEnumerator startBossAttack()
	{
		while (base.gameObject.active && boss != null && attackObjects.Length > 0)
		{
			if (!PlayScene.instance.isPlaySceneBlocked)
			{
				float timerBossAttack = UnityEngine.Random.Range(minTimeBetweenBossAttacks, maxTimeBetweenBossAttacks);
				if (timerBossAttack < 1f)
				{
					timerBossAttack = 1f;
				}
				yield return new WaitForSeconds(timerBossAttack);
				if (!hopping && !bossIsDead)
				{
					hopping = true;
					StopCoroutine("startHopping");
					StartCoroutine("startHopping");
				}
			}
		}
	}

	private IEnumerator startHopping()
	{
		while (hopping)
		{
			yield return new WaitForSeconds(2f);
			boss = PlayScene.instance.GetBoss();
			bossBodyT = PlayScene.instance.GetBossBodyTransform();
			bossLeftHandT = PlayScene.instance.GetBossLeftHandTransform();
			bossRightHandT = PlayScene.instance.GetBossRightHandTransform();
			if (boss != null && boss.isPlayingAction && bossIsDead)
			{
				hopping = false;
				break;
			}
			int leftHandWeaponNum = -1;
			int rightHandWeaponNum = -1;
			float leftHandShortestDistance = 100f;
			float rightHandShortestDistance = 100f;
			float leftHandDistanceToWeapon = 0f;
			float rightHandDistanceToWeapon = 0f;
			bool foundWeapon = false;
			Vector2 leftHandPos = new Vector2(bossLeftHandT.position.x, bossLeftHandT.position.y);
			Vector2 rightHandPos = new Vector2(bossRightHandT.position.x, bossRightHandT.position.y);
			for (int i = 0; i < attackObjects.Length; i++)
			{
				if (weaponT[i] != null && weaponT[i].gameObject.GetComponent<FishMarketItemScript>().checkReady())
				{
					Vector2 itemPos = new Vector2(weaponT[i].position.x, weaponT[i].position.y);
					leftHandDistanceToWeapon = (itemPos - leftHandPos).sqrMagnitude;
					rightHandDistanceToWeapon = (itemPos - rightHandPos).sqrMagnitude;
					if (leftHandDistanceToWeapon < leftHandShortestDistance)
					{
						leftHandWeaponNum = i;
						leftHandShortestDistance = leftHandDistanceToWeapon;
						foundWeapon = true;
					}
					if (rightHandDistanceToWeapon < rightHandShortestDistance)
					{
						rightHandWeaponNum = i;
						rightHandShortestDistance = rightHandDistanceToWeapon;
						foundWeapon = true;
					}
				}
			}
			if (!foundWeapon)
			{
				hopping = false;
				StopCoroutine("startHopping");
			}
			else if ((leftHandShortestDistance < 0.15f || rightHandShortestDistance < 0.15f) && hopping)
			{
				hopping = false;
				StopCoroutine("startHopping");
				bool canThrowTwo = false;
				if (leftHandWeaponNum != rightHandWeaponNum && leftHandShortestDistance < 0.15f && rightHandShortestDistance < 0.15f && UnityEngine.Random.Range(0f, 0.999f) < chanceToUseBothHands)
				{
					canThrowTwo = true;
				}
				if (canThrowTwo)
				{
					StartCoroutine(throwItem(rightHandWeaponNum, Hand.right, 0f));
					StartCoroutine(throwItem(leftHandWeaponNum, Hand.left, 0.5f));
				}
				else if (leftHandShortestDistance >= rightHandShortestDistance)
				{
					StartCoroutine(throwItem(rightHandWeaponNum, Hand.right, 0f));
				}
				else if (leftHandShortestDistance < rightHandShortestDistance)
				{
					StartCoroutine(throwItem(leftHandWeaponNum, Hand.left, 0f));
				}
			}
			else
			{
				float dist2 = 0f;
				dist2 = ((!(leftHandShortestDistance <= rightHandShortestDistance)) ? (weaponT[rightHandWeaponNum].position.x - bossBodyT.position.x) : (weaponT[leftHandWeaponNum].position.x - bossBodyT.position.x));
				if (boss != null)
				{
					boss.PlayHopAction(new Vector3(dist2 * 50f, 250f, 0f));
				}
			}
		}
		yield return null;
	}

	private IEnumerator throwItem(int weaponNum, Hand hand, float delay)
	{
		yield return new WaitForSeconds(delay);
		bossBodyT = PlayScene.instance.GetBossBodyTransform();
		bossLeftHandT = PlayScene.instance.GetBossLeftHandTransform();
		bossRightHandT = PlayScene.instance.GetBossRightHandTransform();
		if ((boss != null && boss.isPlayingAction) || bossIsDead)
		{
			yield break;
		}
		Transform handT = null;
		switch (hand)
		{
		case Hand.right:
			handT = bossRightHandT;
			break;
		case Hand.left:
			handT = bossLeftHandT;
			break;
		}
		Vector3 movePos = new Vector3(weaponT[weaponNum].position.x, weaponT[weaponNum].position.y, handT.localPosition.z);
		GHTool.MoveTo(handT.gameObject, movePos, 0.3f);
		GHTool.RotateTo(handT.gameObject, movePos, 0.3f);
		yield return new WaitForSeconds(0.3f);
		weaponT[weaponNum].gameObject.GetComponent<FishMarketItemScript>().useWeapon();
		GameObject weapon = weaponT[weaponNum].gameObject.GetComponent<FishMarketItemScript>().getObject();
		if (weapon != null)
		{
			GameObject weaponGO = UnityEngine.Object.Instantiate(weapon, handT.position + new Vector3(0f, 0f, -0.54f), Quaternion.identity) as GameObject;
			if (weaponGO != null)
			{
				weaponGO.transform.parent = handT;
			}
		}
		yield return null;
	}

	public void SetHitTrue()
	{
		hitBackToBack = true;
		StartCoroutine(HitBackToBack());
	}

	public void SetAddFlames()
	{
		addFlames = true;
		StartCoroutine(RemoveFlames());
	}

	protected IEnumerator HitBackToBack()
	{
		yield return new WaitForSeconds(3f);
		hitBackToBack = false;
	}

	protected IEnumerator RemoveFlames()
	{
		yield return new WaitForSeconds(3f);
		addFlames = false;
	}
}
