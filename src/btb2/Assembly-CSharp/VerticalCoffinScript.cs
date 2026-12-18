using System.Collections;
using UnityEngine;

public class VerticalCoffinScript : StageObjectScript
{
	public GameObject coffinLid;

	protected bool coffinLidOpen;

	public Transform bossHoldPosition;

	public float timeToHold = 1f;

	protected float timerToHold;

	protected bool dazzed;

	protected GameObject Spikie;

	protected FixedJoint theJoint;

	public AudioClip coffinSound;

	public float timeToMonsterizeBoss = 1f;

	protected bool isMonsterizing;

	public float deepFryerDamage = 15f;

	public float coinPerDamage = 3f;

	public AudioClip monsterizingSound;

	public AudioClip doneMonsterizingSound;

	public GameObject headBoltsPrefab;

	public ParticleSystem monsterizePS;

	public GameObject bossButtSmokePrefab;

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		if (!coffinLidOpen && !isMonsterizing)
		{
			coffinLid.transform.localPosition = Vector3.forward * -0.3f;
			SetLayers(base.gameObject, 10);
		}
		OpenCoffin(1f);
	}

	private void SetLayers(GameObject obj, int layerNum)
	{
		if (null == obj)
		{
			return;
		}
		obj.layer = layerNum;
		foreach (Transform item in obj.transform)
		{
			if (!(null == item))
			{
				SetLayers(item.gameObject, layerNum);
			}
		}
	}

	protected void OpenCoffin(float time)
	{
		if (!coffinLidOpen)
		{
			StartCoroutine(OpenCoffinTrueSoon(time));
			GHTool.MoveBy(coffinLid, Vector3.right * 0.3f, 1f);
			GHTool.RotateBy(coffinLid, Vector3.forward * -25f, 1f);
			if (coffinSound != null)
			{
				GHTool.PlaySound(coffinSound, base.transform.position);
			}
		}
	}

	protected IEnumerator OpenCoffinTrueSoon(float time)
	{
		yield return new WaitForSeconds(time);
		coffinLidOpen = true;
	}

	protected void CloseCoffin(float time)
	{
		if (coffinLidOpen)
		{
			coffinLidOpen = false;
			GHTool.MoveBy(coffinLid, Vector3.left * 0.3f, 1f);
			GHTool.RotateBy(coffinLid, Vector3.forward * 25f, 1f);
			if (coffinSound != null)
			{
				GHTool.PlaySound(coffinSound, base.transform.position);
			}
		}
	}

	protected override void Start()
	{
		base.Start();
		coffinLid.transform.localPosition = Vector3.forward * -0.01f;
	}

	protected virtual void OnTriggerStay(Collider iCollider)
	{
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			DraggableObject component = iCollider.gameObject.GetComponent<DraggableObject>();
			if (component != null && component.isBeingDragged)
			{
				timerToHold += Time.deltaTime;
				if (timerToHold >= timeToHold && !isMonsterizing && coffinLidOpen)
				{
					timerToHold = 0f;
					StartBossMonsterize();
				}
			}
		}
		if (!iCollider.gameObject.GetComponent<WeaponScript>() || iCollider.gameObject.GetComponent<WeaponScript>().weaponID != WeaponID.Spikie)
		{
			return;
		}
		DraggableObject component2 = iCollider.gameObject.GetComponent<DraggableObject>();
		if (!(component2 != null) || !component2.isBeingDragged)
		{
			return;
		}
		timerToHold += Time.deltaTime;
		if (timerToHold >= timeToHold && !isMonsterizing && coffinLidOpen)
		{
			timerToHold = 0f;
			Spikie = iCollider.gameObject;
			StartSpikieMonsterize();
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective54).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective54);
			}
		}
	}

	protected virtual void OnTriggerExit(Collider iCollider)
	{
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			DraggableObject component = iCollider.gameObject.GetComponent<DraggableObject>();
			if (component != null && component.isBeingDragged)
			{
				timerToHold = 0f;
			}
		}
		if ((bool)iCollider.gameObject.GetComponent<BensWeaponScript>())
		{
			DraggableObject component2 = iCollider.gameObject.GetComponent<DraggableObject>();
			if (component2 != null && component2.isBeingDragged)
			{
				timerToHold = 0f;
			}
		}
	}

	protected virtual void StartBossMonsterize()
	{
		isMonsterizing = true;
		BossScript boss = PlayScene.instance.GetBoss();
		boss.LockBoss(fixBodyPartRotationPosition: true);
		boss.gameObject.transform.position = bossHoldPosition.position + Vector3.back * 0.03f;
		boss.transform.localScale = Vector3.one * 0.65f;
		if (boss.IsBossDead())
		{
			dazzed = true;
		}
		StartCoroutine(MonsterizeBoss(timeToMonsterizeBoss));
	}

	protected virtual void StartSpikieMonsterize()
	{
		isMonsterizing = true;
		Spikie.transform.position = bossHoldPosition.position + Vector3.back * 0.03f;
		Spikie.transform.localScale = Vector3.one * 0.65f;
		Spikie.transform.rigidbody.isKinematic = true;
		Spikie.transform.rotation = Quaternion.identity;
		StartCoroutine(MonsterizeSpikie(timeToMonsterizeBoss));
	}

	protected IEnumerator MonsterizeBoss(float time)
	{
		CloseCoffin(time / 3f);
		yield return new WaitForSeconds(time / 3f);
		monsterizePS.enableEmission = true;
		monsterizePS.Play();
		BossScript theBoss = PlayScene.instance.GetBoss();
		coffinLid.GetComponent<AutoShakeScript>().shakeFlag = true;
		int damageBossIterations = 3;
		for (int i = 0; i < damageBossIterations; i++)
		{
			if (Random.value < 0.4f)
			{
				PlayScene.instance.GetBoss().PlaySound(BossSound.Ouch0);
			}
			else if (Random.value < 0.34f)
			{
				PlayScene.instance.GetBoss().PlaySound(BossSound.Ouch1);
			}
			else
			{
				PlayScene.instance.GetBoss().PlaySound(BossSound.Ouch2);
			}
			if (monsterizingSound != null)
			{
				GHTool.PlaySound(monsterizingSound, base.transform.position);
			}
			yield return new WaitForSeconds(time / (float)damageBossIterations);
		}
		PlayScene.instance.GetBoss().PlayBossTurnsIntoMonsterAction(headBoltsPrefab);
		coffinLid.GetComponent<AutoShakeScript>().shakeFlag = false;
		monsterizePS.enableEmission = false;
		OpenCoffin(time / 3f);
		yield return new WaitForSeconds(time / 3f);
		if (dazzed)
		{
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective40).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective40);
			}
		}
		else
		{
			PlayScene.instance.GetBoss().SetBossExpression(BossExpression.Angry, iForceExpressionChange: false, 1.5f);
			if (doneMonsterizingSound != null)
			{
				GHTool.PlaySound(doneMonsterizingSound, base.transform.position);
			}
		}
		EndBossMonsterization();
	}

	protected IEnumerator MonsterizeSpikie(float time)
	{
		CloseCoffin(time / 3f);
		yield return new WaitForSeconds(time / 3f);
		monsterizePS.enableEmission = true;
		monsterizePS.Play();
		coffinLid.GetComponent<AutoShakeScript>().shakeFlag = true;
		int damageBossIterations = 3;
		for (int i = 0; i < damageBossIterations; i++)
		{
			if (monsterizingSound != null)
			{
				GHTool.PlaySound(monsterizingSound, base.transform.position);
			}
			yield return new WaitForSeconds(time / (float)damageBossIterations);
		}
		monsterizePS.enableEmission = false;
		OpenCoffin(time / 3f);
		yield return new WaitForSeconds(time / 3f);
		if (doneMonsterizingSound != null)
		{
			GHTool.PlaySound(doneMonsterizingSound, base.transform.position);
		}
		EndSpikieMonsterization();
	}

	protected virtual void EndBossMonsterization()
	{
		timerToHold = 0f;
		PlayScene.instance.GetBoss().UnlockBoss();
		isMonsterizing = false;
		GHTool.MoveTo(PlayScene.instance.GetBoss().gameObject, new Vector3(PlayScene.instance.GetBoss().gameObject.transform.position.x - 0.4f, PlayScene.instance.GetBoss().gameObject.transform.position.y, -0.5f), 0.1f);
		GHTool.ScaleTo(PlayScene.instance.GetBoss().gameObject, Vector3.one, 0.4f);
	}

	protected virtual void EndSpikieMonsterization()
	{
		timerToHold = 0f;
		isMonsterizing = false;
		Spikie.transform.rigidbody.isKinematic = false;
		coffinLid.GetComponent<AutoShakeScript>().shakeFlag = false;
		GHTool.MoveTo(Spikie, new Vector3(Spikie.transform.position.x - 0.4f, Spikie.transform.position.y, -0.48f), 0.1f);
		GHTool.ScaleTo(Spikie, Vector3.one * 2f, 0.4f);
	}
}
