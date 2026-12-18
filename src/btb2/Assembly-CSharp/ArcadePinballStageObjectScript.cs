using System.Collections;
using UnityEngine;

public class ArcadePinballStageObjectScript : StageObjectScript
{
	public GameObject flipperUp;

	public GameObject flipperDown;

	public Transform hitBox;

	public GameObject hitPS;

	public GameObject hoopObj;

	public float chanceToAttachHoop = 0.05f;

	public AudioClip flipperSound;

	public AudioClip scoreSound;

	public AudioClip flyawaySound;

	protected bool flipped;

	protected float flytime = 1f;

	protected float maxSpins = 5f;

	protected int timesFlipped;

	protected override void Start()
	{
		base.Start();
		if (hitBox != null)
		{
			hitBox.position = new Vector3(hitBox.position.x, hitBox.position.y, -0.5f);
		}
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		base.ClickAction(iBeganPos, iCurrentPos);
		if (!flipped && flipperUp != null && flipperDown != null)
		{
			flipped = true;
			StartCoroutine(flip());
		}
	}

	private IEnumerator flip()
	{
		if (flipperSound != null)
		{
			GHTool.PlaySound(flipperSound, base.transform.position);
		}
		if (flipperUp == null || flipperDown == null || hitBox == null)
		{
			yield break;
		}
		flipperUp.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
		flipperDown.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
		bool playHurtAction = false;
		Collider[] colliders = Physics.OverlapSphere(hitBox.position, 0.5f);
		for (int i = 0; i < colliders.Length; i++)
		{
			GameObject tempGO = colliders[i].gameObject;
			if (tempGO.tag == GHConst.TAG_BODY_PART)
			{
				playHurtAction = true;
			}
			Rigidbody tempRigidBody = tempGO.rigidbody;
			if (tempRigidBody != null)
			{
				tempRigidBody.AddForce(Random.Range(-50, 50), 400f, 0f, ForceMode.Acceleration);
			}
		}
		if (playHurtAction)
		{
			timesFlipped++;
			if (PlayScene.instance.GetCurrentStage().gameObject.GetComponent<ArcadeStageScript>() != null)
			{
				PlayScene.instance.GetCurrentStage().gameObject.GetComponent<ArcadeStageScript>().arcadeUpdateScore(2);
			}
			PlayScene.instance.GetBoss().AttackBoss(10f, 3f, WoundID.Bruise, WeaponID.None, null);
			if (hitPS != null)
			{
				PlayScene.instance.InstantiateManagedGO(hitPS, PlayScene.instance.GetBossBodyTransform().position, Quaternion.identity);
			}
			if (chanceToAttachHoop > Random.Range(0f, 0.999f) || timesFlipped >= 10)
			{
				StartCoroutine(makeBossGoInBasket());
			}
		}
		yield return new WaitForSeconds(0.2f);
		flipperUp.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
		flipperDown.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
		yield return new WaitForSeconds(0.2f);
		flipped = false;
	}

	public void buttonClick(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		ClickAction(iBeganPos, iCurrentPos);
	}

	protected IEnumerator makeBossGoInBasket()
	{
		BossScript bossScript = PlayScene.instance.GetBoss();
		if (bossScript != null)
		{
			bossScript.body.transform.parent = bossScript.head.transform;
			bossScript.leftFoot.transform.parent = bossScript.head.transform;
			bossScript.rightFoot.transform.parent = bossScript.head.transform;
			bossScript.leftHand.transform.parent = bossScript.head.transform;
			bossScript.rightHand.transform.parent = bossScript.head.transform;
			bossScript.head.collider.isTrigger = true;
			bossScript.body.collider.isTrigger = true;
			bossScript.leftFoot.collider.isTrigger = true;
			bossScript.rightFoot.collider.isTrigger = true;
			bossScript.leftHand.collider.isTrigger = true;
			bossScript.rightHand.collider.isTrigger = true;
			if (flyawaySound != null)
			{
				GHTool.PlaySound(flyawaySound, bossScript.head.transform.position);
			}
			GHTool.MoveBy(bossScript.head.gameObject, new Vector3((hoopObj.transform.position.x - bossScript.head.transform.position.x) / 2f, 4f, 0f), flytime);
			for (int i = 0; (float)i < maxSpins; i++)
			{
				GHTool.RotateBy(bossScript.head.gameObject, new Vector3(0f, 0f, 270f), flytime / maxSpins);
				yield return new WaitForSeconds(flytime / maxSpins);
			}
			GHTool.MoveTo(bossScript.head.gameObject, new Vector3(hoopObj.transform.position.x, hoopObj.transform.position.y, bossScript.head.transform.localPosition.z), flytime);
			yield return new WaitForSeconds(flytime);
			bossScript.body.transform.parent = bossScript.transform;
			bossScript.leftFoot.transform.parent = bossScript.transform;
			bossScript.rightFoot.transform.parent = bossScript.transform;
			bossScript.leftHand.transform.parent = bossScript.transform;
			bossScript.rightHand.transform.parent = bossScript.transform;
			bossScript.head.collider.isTrigger = false;
			bossScript.body.collider.isTrigger = false;
			bossScript.leftFoot.collider.isTrigger = false;
			bossScript.rightFoot.collider.isTrigger = false;
			bossScript.leftHand.collider.isTrigger = false;
			bossScript.rightHand.collider.isTrigger = false;
			if (scoreSound != null)
			{
				GHTool.PlaySound(scoreSound, base.transform.position);
			}
			if (hoopObj != null && hoopObj.GetComponent<ArcadeHoopStageObjectScript>() != null)
			{
				hoopObj.GetComponent<ArcadeHoopStageObjectScript>().AttachBossToHoop();
				if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective38).objectiveState == ObjectiveState.Showing)
				{
					GameModel.instance.CompleteObjective(ObjectiveID.Objective38);
				}
			}
			GameModel.instance.AddCoins(10f, IncomeType.None);
			if (PlayScene.instance.GetCurrentStage().gameObject.GetComponent<ArcadeStageScript>() != null)
			{
				PlayScene.instance.GetCurrentStage().gameObject.GetComponent<ArcadeStageScript>().arcadeUpdateScore(10);
			}
			timesFlipped = 0;
		}
		yield return null;
	}
}
