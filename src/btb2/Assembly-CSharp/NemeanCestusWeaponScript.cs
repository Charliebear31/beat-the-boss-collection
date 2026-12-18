using System.Collections;
using UnityEngine;

public class NemeanCestusWeaponScript : WeaponScript
{
	public float punchTime = 0.3f;

	public float chanceToNutPunchSpecial = 0.5f;

	public bool constrainNutPunchByLevel = true;

	public GameObject[] specialExplosionPSPrefab;

	public AudioClip[] punchSounds;

	public float chanceToRemoveLimbs = 0.2f;

	public Transform mouthTransform;

	public ParticleSystem tailPS;

	public ParticleSystem mouthPS;

	protected bool onRight;

	protected Vector3 targetPosition = Vector3.zero;

	protected Vector3 initialPosition = Vector3.zero;

	protected NemeanCestusWeaponManager manager;

	protected bool isSpecial;

	protected bool isNutPunchSpecial;

	public override void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
	{
		base.weaponLevelInInt = iWeaponLevel;
		Transform transform = PlayScene.instance.GetCurrentBoss().head.transform;
		if (iWeaponPosition.x > transform.position.x)
		{
			onRight = true;
		}
		if (!onRight)
		{
			GetComponent<tk2dSprite>().scale = new Vector3(-1f, 1f, 1f);
		}
		Vector3 position = transform.position;
		Vector3 vector = Quaternion.AngleAxis((!onRight) ? Random.Range(-20f, 80f) : Random.Range(-80f, 20f), Vector3.forward) * (((!onRight) ? Vector3.left : Vector3.right) * 1.2f);
		position += vector;
		if (weaponInFrontOfBoss)
		{
			position.z = -0.54f;
		}
		else
		{
			position.z = -0.48f;
		}
		base.transform.position = position;
		initialPosition = position;
		Vector3 forward = transform.position - base.transform.position;
		Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		base.transform.rotation = rotation;
		targetPosition = transform.position;
		if (weaponInFrontOfBoss)
		{
			targetPosition.z = -0.54f;
		}
		else
		{
			targetPosition.z = -0.48f;
		}
	}

	public void doPunch(NemeanCestusWeaponManager iManager, bool isSpecial)
	{
		manager = iManager;
		this.isSpecial = isSpecial;
		if (isSpecial)
		{
			if ((!constrainNutPunchByLevel || base.weaponLevelInInt > 0) && Random.value < chanceToNutPunchSpecial)
			{
				base.transform.localScale = Vector3.one * 0.5f;
				targetPosition = PlayScene.instance.GetCurrentBoss().body.transform.position + PlayScene.instance.GetCurrentBoss().body.transform.rotation * (Vector3.down * 0.15f);
				Quaternion rotation = Quaternion.LookRotation(targetPosition - base.transform.position, new Vector3(0f, 0f, -1f));
				rotation.x = 0f;
				rotation.y = 0f;
				base.transform.rotation = rotation;
				GHTool.MoveTo(base.gameObject, targetPosition, punchTime, 0f, EZAnimation.EASING_TYPE.ExponentialIn, null, null);
				isNutPunchSpecial = true;
			}
			else
			{
				base.gameObject.GetComponent<tk2dSprite>().scale = new Vector3((!onRight) ? (-1.6f) : 1.6f, 1.6f, 1f);
				base.gameObject.GetComponent<BoxCollider>().size = base.gameObject.GetComponent<BoxCollider>().size * 1.6f;
				if (mouthPS != null)
				{
					mouthPS.enableEmission = true;
					mouthPS.Play();
				}
				if (tailPS != null)
				{
					tailPS.enableEmission = true;
					tailPS.Play();
				}
				GHTool.MoveTo(base.gameObject, targetPosition, punchTime, 0f, EZAnimation.EASING_TYPE.ExponentialIn, null, null);
			}
		}
		else
		{
			StartCoroutine(DestroySoon(punchTime + 0.02f));
			GHTool.MoveTo(base.gameObject, targetPosition, punchTime, 0f, EZAnimation.EASING_TYPE.ExponentialIn, null, null);
		}
		StartCoroutine(WaitAndPlayPunch(punchTime / 1.9f));
	}

	protected IEnumerator WaitAndPlayPunch(float time)
	{
		yield return new WaitForSeconds(time);
		GHTool.PlaySound(punchSounds, base.transform.position);
	}

	protected void OnTriggerEnter(Collider iCollider)
	{
		if (!(iCollider.gameObject.tag == GHConst.TAG_BODY_PART) || hasCollided)
		{
			return;
		}
		hasCollided = true;
		SendBossDamage(iCollider);
		GHTool.PlaySound(collideBossSounds, base.transform.position);
		Vector3 position = base.transform.position;
		if (mouthTransform != null)
		{
			position = mouthTransform.position;
		}
		else
		{
			position = iCollider.transform.position + (iCollider.transform.position - base.transform.position) * -0.15f;
			position.z = base.transform.position.z + 0.0001f;
		}
		if (isSpecial)
		{
			if (isNutPunchSpecial)
			{
				PlayScene.instance.GetCurrentBoss().PlayBossKickInTheNutsAction(1.95f);
				GHTool.StopAnimation(base.gameObject);
				StartCoroutine(DoAFewNutHits(0.095f, 4, iCollider));
			}
			else
			{
				iCollider.attachedRigidbody.AddForce((targetPosition - initialPosition) * explosionForce, ForceMode.Acceleration);
				PlayScene.instance.InstantiateManagedGO(specialExplosionPSPrefab[Random.Range(0, specialExplosionPSPrefab.Length)], position, base.transform.rotation);
				GHTool.StopAnimation(base.gameObject);
				StartCoroutine(DoAFewHits(0.075f, Random.Range(2, 6), iCollider));
				if (GameModel.IsRatedR() && Random.value < chanceToRemoveLimbs && iCollider.gameObject.GetComponent<BodyPart>() != null && iCollider.gameObject.GetComponent<BodyPart>().bodyPartType != 0)
				{
					PlayScene.instance.GetCurrentBoss().SeverBossLimb(iCollider.gameObject.GetComponent<BodyPart>().bodyPartType);
				}
			}
		}
		else
		{
			Vector3 force = (targetPosition - initialPosition) * explosionForce;
			force.y *= explosionUpwardMult;
			if (explosionUpwardMult != 0f)
			{
				force.x /= explosionUpwardMult;
			}
			iCollider.attachedRigidbody.AddForce(force, ForceMode.Acceleration);
			PlayScene.instance.InstantiateManagedGO(GetExplosionPrefabOnBoss(), position, base.transform.rotation);
			if (manager != null)
			{
				manager.ReportHit(onRight);
			}
		}
		base.collider.enabled = false;
	}

	protected IEnumerator DestroySoon(float time)
	{
		yield return new WaitForSeconds(time);
		Object.Destroy(base.gameObject);
	}

	protected IEnumerator DoAFewNutHits(float time, int hits, Collider iCollider)
	{
		for (int i = 0; i < hits; i++)
		{
			Vector3 newPos = base.transform.position + (PlayScene.instance.GetCurrentBoss().body.transform.position + PlayScene.instance.GetCurrentBoss().body.transform.rotation * (Vector3.down * 0.15f) - base.transform.position) * i / hits;
			newPos.z = -0.54f;
			base.transform.position = newPos;
			yield return new WaitForSeconds(time);
			PlayScene.instance.InstantiateManagedGO(specialExplosionPSPrefab[Random.Range(0, specialExplosionPSPrefab.Length)], mouthTransform.position, base.transform.rotation);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
		}
		yield return new WaitForSeconds(time);
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective68).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective68);
		}
		Object.DestroyImmediate(base.gameObject);
	}

	protected IEnumerator DoAFewHits(float time, int hits, Collider iCollider)
	{
		for (int i = 0; i < hits; i++)
		{
			base.transform.position = base.transform.position + base.transform.rotation * (Vector3.up * 0.2f);
			yield return new WaitForSeconds(time);
			PlayScene.instance.InstantiateManagedGO(specialExplosionPSPrefab[Random.Range(0, specialExplosionPSPrefab.Length)], mouthTransform.position, base.transform.rotation);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
		}
		GHTool.MoveBy(base.gameObject, base.transform.rotation * Vector3.up, time);
		yield return new WaitForSeconds(time);
		Object.DestroyImmediate(base.gameObject);
	}
}
