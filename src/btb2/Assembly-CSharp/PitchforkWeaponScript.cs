using System.Collections;
using UnityEngine;

public class PitchforkWeaponScript : PointTowardsBossActionMeleeWeapon
{
	private int numberOfHits;

	private bool canStab = true;

	public int hitsToStab = 5;

	private bool isStabbed;

	public float stabTime = 5f;

	public GameObject tip;

	public GameObject bloodPrefab;

	private int bloodLevel;

	public int numberOfBloodLevels = 3;

	public string bloodStringName;

	public GameObject fakePitchforkPrefab;

	protected GameObject theFakePitchfork;

	protected Rigidbody oldAttached;

	protected bool fakePitchforkStabbed;

	public static int stuckCount;

	protected override void Start()
	{
		base.Start();
		if (!GameModel.isTestMode)
		{
		}
	}

	protected override void Update()
	{
		base.Update();
		if (!isStabbed)
		{
			return;
		}
		if (!dragScript.isBeingDragged)
		{
			if (theFakePitchfork == null)
			{
				theFakePitchfork = Object.Instantiate(fakePitchforkPrefab, base.transform.position, base.transform.rotation) as GameObject;
				theFakePitchfork.transform.parent = tip.GetComponent<HingeJoint>().connectedBody.gameObject.transform;
				theFakePitchfork.GetComponent<tk2dSprite>().spriteId = base.gameObject.GetComponent<tk2dSprite>().spriteId;
				StopCoroutine("RemoveJointsSoon");
				HingeJoint[] componentsInChildren = GetComponentsInChildren<HingeJoint>();
				HingeJoint[] array = componentsInChildren;
				foreach (HingeJoint hingeJoint in array)
				{
					oldAttached = hingeJoint.connectedBody;
					MonoBehaviour.print("olattached:" + oldAttached.gameObject.name);
					hingeJoint.connectedBody = null;
				}
				base.transform.position = GHConst.POS_OFF_SCREEN;
				fakePitchforkStabbed = true;
			}
			else if (theFakePitchfork.GetComponent<DraggableObject>().isBeingDragged)
			{
				MonoBehaviour.print("hey!!");
				base.transform.position = theFakePitchfork.transform.position;
				base.transform.rotation = theFakePitchfork.transform.rotation;
				HingeJoint[] componentsInChildren2 = GetComponentsInChildren<HingeJoint>();
				HingeJoint[] array2 = componentsInChildren2;
				foreach (HingeJoint hingeJoint2 in array2)
				{
					hingeJoint2.connectedBody = oldAttached;
				}
				PlayScene.instance.swapDraggableObject(theFakePitchfork.GetComponent<DraggableObject>(), dragScript);
				dragScript.touchBegan(base.transform.position);
				Object.Destroy(theFakePitchfork);
				fakePitchforkStabbed = false;
			}
		}
		if (!fakePitchforkStabbed && (tip.transform.position - tip.GetComponent<HingeJoint>().connectedBody.gameObject.transform.position).sqrMagnitude > 0.15f)
		{
			GameObject gameObject = null;
			gameObject = explosionPSOnBossPrefab[base.weaponLevelInInt];
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, tip.GetComponent<HingeJoint>().connectedBody.gameObject.transform.position);
			GHTool.PlaySound(collideBossSounds, tip.GetComponent<HingeJoint>().connectedBody.gameObject.transform.position);
			StopAllCoroutines();
			StartCoroutine(RunHitCoolDownTimer());
			performUnstab();
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		float sqrMagnitude = base.gameObject.rigidbody.velocity.sqrMagnitude;
		GameObject gameObject = null;
		if (!hasCollidedBoss && iCollision.gameObject.tag == GHConst.TAG_BODY_PART && sqrMagnitude >= hitBossVelocitySquare)
		{
			gameObject = explosionPSOnBossPrefab[base.weaponLevelInInt];
			SendBossMeleeDamage(iCollision, dragScript.isBeingDragged);
			hasCollidedBoss = true;
			StartCoroutine(RunHitCoolDownTimer());
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollision.transform.position);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
			numberOfHits++;
			if (numberOfHits > hitsToStab && canStab && dragScript.isBeingDragged && (iCollision.gameObject.name == "head" || iCollision.gameObject.name == "body"))
			{
				performStab(iCollision);
			}
			int num = (int)(Random.value * 100f);
			if (numberOfHits <= 1)
			{
				AddBlood();
			}
			else if (numberOfHits <= 3 && num < 50)
			{
				AddBlood();
			}
			else if (numberOfHits <= 5 && num < 10)
			{
				AddBlood();
			}
		}
		else if (sqrMagnitude >= hitWallVelocitySquare && iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			gameObject = explosionPSOnWallPrefab[base.weaponLevelInInt];
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
		}
		if (iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			GHTool.PlaySound(collideWallSounds, base.transform.position);
		}
	}

	private void performStab(Collision iCollision)
	{
		stuckCount++;
		isStabbed = true;
		Vector3 position = base.transform.position;
		position = iCollision.gameObject.transform.position + 1.4f * (base.transform.position - base.collider.bounds.center);
		base.transform.position = position;
		base.collider.isTrigger = true;
		numberOfHits = 0;
		if (tip != null)
		{
			HingeJoint hingeJoint = tip.AddComponent<HingeJoint>();
			HingeJoint hingeJoint2 = tip.AddComponent<HingeJoint>();
			hingeJoint.axis = Vector3.up;
			hingeJoint2.axis = Vector3.left;
			JointLimits limits = default(JointLimits);
			limits.max = 0.001f;
			limits.min = 0f;
			hingeJoint.limits = limits;
			hingeJoint2.limits = limits;
			hingeJoint.connectedBody = iCollision.rigidbody;
			hingeJoint2.connectedBody = iCollision.rigidbody;
			if (Random.value > 0.7f && GameModel.IsRatedR())
			{
				BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
				if (currentBoss != null)
				{
					currentBoss.SeverBossLimb(BodyPartType.Head);
				}
			}
		}
		StartCoroutine(RemoveJointsSoon());
		canStab = false;
		StartCoroutine(CanStabAgainSoon());
		useRotationAction = false;
	}

	protected virtual void AddBlood()
	{
		Transform transform = base.gameObject.transform.FindChild("Blood");
		GameObject gameObject;
		if (transform == null)
		{
			gameObject = Object.Instantiate(bloodPrefab) as GameObject;
			gameObject.name = "Blood";
			gameObject.transform.parent = base.gameObject.transform;
			gameObject.transform.localPosition = Vector3.zero;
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
		if (bloodLevel >= 3 && numberOfBloodLevels >= 3)
		{
			num = component.GetSpriteIdByName(bloodStringName + "3");
		}
		else if (bloodLevel == 2 && numberOfBloodLevels >= 2)
		{
			num = component.GetSpriteIdByName(bloodStringName + "2");
		}
		else if (bloodLevel <= 1 && numberOfBloodLevels >= 1)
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

	private IEnumerator RemoveJointsSoon()
	{
		yield return new WaitForSeconds(stabTime);
		if (fakePitchforkStabbed)
		{
			base.transform.position = theFakePitchfork.transform.position;
			base.transform.rotation = theFakePitchfork.transform.rotation;
			HingeJoint[] destroyJoints = GetComponentsInChildren<HingeJoint>();
			HingeJoint[] array = destroyJoints;
			foreach (HingeJoint joint in array)
			{
				joint.connectedBody = oldAttached;
			}
			Object.Destroy(theFakePitchfork);
			fakePitchforkStabbed = false;
		}
		performUnstab();
	}

	private void performUnstab()
	{
		if (fakePitchforkStabbed)
		{
			return;
		}
		Debug.Log("Pitchfork Unstab");
		HingeJoint[] componentsInChildren = GetComponentsInChildren<HingeJoint>();
		HingeJoint[] array = componentsInChildren;
		foreach (HingeJoint obj in array)
		{
			Object.Destroy(obj);
		}
		useRotationAction = true;
		isStabbed = false;
		canStab = true;
		stuckCount--;
		if (GameModel.IsRatedR())
		{
			BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
			if (currentBoss != null)
			{
				currentBoss.AttachBossLimbs();
			}
		}
		base.collider.isTrigger = false;
	}

	private IEnumerator CanStabAgainSoon()
	{
		yield return new WaitForSeconds(1f);
		canStab = true;
	}
}
