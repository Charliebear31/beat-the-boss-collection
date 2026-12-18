using System.Collections;
using UnityEngine;

public class ArcadeHadokenScript : MonoBehaviour
{
	public float HadokenSpeed = 5f;

	public GameObject collisionPS;

	public AudioClip collisionSound;

	public AudioClip creationSound;

	protected float flip = 1f;

	protected Transform theTransform;

	protected bool collidedWithBoss;

	public float shinkuChance = 0.1f;

	protected bool doShinku;

	protected bool shinkuActive;

	protected virtual void Start()
	{
		base.transform.parent = PlayScene.instance.GetCurrentStage().transform;
		if (shinkuChance > Random.Range(0f, 0.999f))
		{
			doShinku = true;
			HadokenSpeed *= 2f;
		}
		if (creationSound != null)
		{
			GHTool.PlaySound(creationSound, base.transform.position);
		}
		theTransform = base.transform;
		float aspect = PlayScene.instance.mainCamera.aspect;
		flip = 1 - Random.Range(0, 2) * 2;
		theTransform.localScale = new Vector3(theTransform.localScale.x * flip, theTransform.localScale.y, theTransform.localScale.z);
		theTransform.position = new Vector3(flip * aspect, PlayScene.instance.GetBossBodyTransform().position.y, base.transform.position.z);
	}

	protected virtual void Update()
	{
		if (!shinkuActive)
		{
			float deltaTime = Time.deltaTime;
			theTransform.position += new Vector3(HadokenSpeed * (0f - flip) * deltaTime, 0f, 0f);
		}
	}

	protected virtual void OnTriggerEnter(Collider iCollider)
	{
		if (collidedWithBoss || !(iCollider.tag == GHConst.TAG_BODY_PART))
		{
			return;
		}
		collidedWithBoss = true;
		if (doShinku)
		{
			StartCoroutine(shinku(iCollider));
			shinkuActive = true;
			return;
		}
		PlayScene.instance.GetBossBodyTransform().rigidbody.AddForce(new Vector3(10f * (0f - flip), 10f, 0f), ForceMode.VelocityChange);
		PlayScene.instance.GetBossBodyTransform().rigidbody.AddTorque(new Vector3(0f, 0f, flip * 1000f), ForceMode.VelocityChange);
		if (collisionPS != null)
		{
			PlayScene.instance.InstantiateManagedGO(collisionPS, iCollider.transform.position + new Vector3(0f, 0f, -0.1f), Quaternion.identity);
		}
		if (collisionSound != null)
		{
			GHTool.PlaySound(collisionSound, iCollider.transform.position);
		}
		PlayScene.instance.GetBoss().AttackBoss(10f, 3f, WoundID.Burn, WeaponID.None, iCollider.GetComponent<BodyPart>());
		if (PlayScene.instance.GetCurrentStage().gameObject.GetComponent<ArcadeStageScript>() != null)
		{
			PlayScene.instance.GetCurrentStage().gameObject.GetComponent<ArcadeStageScript>().arcadeUpdateScore(3);
		}
	}

	private IEnumerator shinku(Collider iCollider)
	{
		base.gameObject.AddComponent<FixedJoint>().connectedBody = PlayScene.instance.GetBossBodyTransform().rigidbody;
		int hits = 6;
		Vector3 orgPos = base.transform.position;
		BossScript boss = PlayScene.instance.GetBoss();
		while (hits > 0)
		{
			GHTool.MoveBy(base.gameObject, new Vector3(0.05f, 0f, 0f), 0.2f);
			PlayScene.instance.GetBossBodyTransform().rigidbody.AddForce(new Vector3(10f * (0f - flip), 0f, 0f), ForceMode.VelocityChange);
			if (collisionPS != null)
			{
				PlayScene.instance.InstantiateManagedGO(collisionPS, iCollider.transform.position + new Vector3(0f, 0f, -0.1f), Quaternion.identity);
			}
			if (collisionSound != null)
			{
				GHTool.PlaySound(collisionSound, iCollider.transform.position);
			}
			boss.AttackBoss(5f, 2f, WoundID.Burn, WeaponID.None, iCollider.GetComponent<BodyPart>());
			yield return new WaitForSeconds(0.2f);
			base.transform.position = orgPos;
			hits--;
		}
		Object.Destroy(base.gameObject.GetComponent<FixedJoint>());
		boss.body.rigidbody.AddForce(new Vector3(10f * (0f - flip), 10f, 0f), ForceMode.VelocityChange);
		boss.body.rigidbody.AddTorque(new Vector3(0f, 0f, flip * 1000f), ForceMode.VelocityChange);
		shinkuActive = false;
		if (PlayScene.instance.GetCurrentStage().gameObject.GetComponent<ArcadeStageScript>() != null)
		{
			PlayScene.instance.GetCurrentStage().gameObject.GetComponent<ArcadeStageScript>().arcadeUpdateScore(10);
		}
		yield return null;
	}
}
