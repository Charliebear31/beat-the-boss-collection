using System.Collections;
using UnityEngine;

public class PlungerWeaponScript : ArrowWeaponScript
{
	public GameObject Tugger;

	public GameObject Anchor;

	public GameObject MasterRope;

	public GameObject AttachPoint;

	private FixedJoint jointReference;

	public bool bossCaught;

	private GameObject bossRef;

	private Collision bossCollision;

	private bool pullFlag;

	public GameObject EffectsPS;

	public GameObject psPoint;

	private double updateTime = 0.1;

	private double timestamp;

	public float PullWaitTime = 1.1f;

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		StartCoroutine(AutoPull());
	}

	protected override void Update()
	{
		base.Update();
		if ((double)Time.fixedTime - timestamp > updateTime)
		{
			timestamp = Time.time;
			if (GameController.instance.currentBossRef.head.gameObject != null)
			{
				bossRef = GameController.instance.currentBossRef.head.gameObject;
			}
			if (bossRef.gameObject != null && (base.gameObject.transform.position - bossRef.gameObject.transform.position).sqrMagnitude < 30f)
			{
				StartCoroutine(QuickPull());
			}
		}
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
		Vector3 zero = Vector3.zero;
		GameObject gameObject = base.gameObject;
		if (autoAim || aimPosition == Vector3.zero)
		{
			Vector3 vector = (bossHead.transform.position - bossBody.transform.position) * Random.value + bossBody.transform.position;
			zero = vector - gameObject.transform.position;
		}
		else
		{
			zero = aimPosition - gameObject.transform.position;
		}
		gameObject.rigidbody.AddForce(zero.normalized * initialForce * gameObject.rigidbody.mass);
		Quaternion rotation = Quaternion.LookRotation(zero, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		gameObject.transform.rotation = rotation;
		GHUtility.PlaySound(creationSounds, base.transform.position);
	}

	public void ReleaseBoss()
	{
		if (jointReference != null)
		{
			jointReference.connectedBody = null;
		}
		FixedJoint obj = jointReference;
		jointReference = null;
		Object.Destroy(obj);
		GetComponent<Collider>().isTrigger = true;
	}

	private void OnTriggerEnter(Collider iCollider)
	{
		if (bossCaught && pullFlag)
		{
			if (iCollider.gameObject.name == "Bottom Wall" || iCollider.gameObject.name == "Top Wall" || iCollider.gameObject.name == "Left Wall" || iCollider.gameObject.name == "Right Wall")
			{
				if (jointReference != null)
				{
					jointReference.connectedBody = null;
				}
				FixedJoint obj = jointReference;
				jointReference = null;
				Object.Destroy(obj);
				GHUtility.PlaySound(collideWallSounds, base.transform.position);
				GetComponent<Collider>().isTrigger = true;
				if (bossRef != null)
				{
					DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, bossRef.transform.position);
				}
				if (Anchor != null && !Anchor.GetComponent<Rigidbody>().isKinematic)
				{
					Anchor.transform.parent = null;
					Anchor.GetComponent<Collider>().enabled = false;
					Anchor.GetComponent<Rigidbody>().velocity = Vector3.zero;
					Anchor.GetComponent<Rigidbody>().angularVelocity = Vector3.zero;
					Anchor.GetComponent<Rigidbody>().inertiaTensorRotation = Quaternion.identity;
					Anchor.GetComponent<Rigidbody>().inertiaTensor = Vector3.zero;
					Anchor.GetComponent<Rigidbody>().isKinematic = true;
				}
				GameObject gameObject = Object.Instantiate(EffectsPS, psPoint.transform.position, Quaternion.identity) as GameObject;
				StartCoroutine(AutoDestroy());
			}
		}
		else if (iCollider.gameObject.name == "head" && !bossCaught)
		{
			MonoBehaviour.print("boss has been hit!");
			if (base.gameObject.GetComponent<FixedJoint>() == null)
			{
				if (base.gameObject.GetComponent<FixedJoint>() == null)
				{
					base.gameObject.AddComponent(typeof(FixedJoint));
				}
				Vector3 forward = iCollider.gameObject.transform.position - base.transform.position;
				Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
				rotation.x = 0f;
				rotation.y = 0f;
				base.transform.rotation = rotation;
				Vector3 position = AttachPoint.gameObject.transform.position;
				position.z = iCollider.gameObject.transform.position.z;
				iCollider.gameObject.transform.position = position;
				base.gameObject.GetComponent<FixedJoint>().connectedBody = iCollider.gameObject.rigidbody;
				base.gameObject.GetComponent<Rigidbody>().velocity = Vector3.zero;
				base.gameObject.GetComponent<Rigidbody>().angularVelocity = Vector3.zero;
				base.gameObject.GetComponent<Rigidbody>().inertiaTensorRotation = Quaternion.identity;
				base.gameObject.GetComponent<Rigidbody>().inertiaTensor = Vector3.zero;
				bossRef = iCollider.gameObject;
				jointReference = base.gameObject.GetComponent<FixedJoint>();
				bossCaught = true;
				SendBossDamage(iCollider);
				Vector3 iPosition = (base.transform.position + iCollider.transform.position) / 2f;
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, iPosition, iCollider.gameObject);
				GameObject gameObject2 = Object.Instantiate(EffectsPS, psPoint.transform.position, Quaternion.identity) as GameObject;
				bossRef = iCollider.gameObject;
			}
		}
		else if (iCollider.gameObject.name == "Bottom Wall" || iCollider.gameObject.name == "Top Wall" || iCollider.gameObject.name == "Left Wall" || iCollider.gameObject.name == "Right Wall")
		{
			GHUtility.PlaySound(collideWallSounds, base.transform.position);
			GetComponent<Collider>().isTrigger = true;
			GameObject gameObject3 = Object.Instantiate(EffectsPS, psPoint.transform.position, Quaternion.identity) as GameObject;
		}
	}

	private IEnumerator AutoDestroy()
	{
		yield return new WaitForSeconds(0.5f);
		Object.Destroy(base.gameObject);
	}

	private IEnumerator QuickPull()
	{
		yield return new WaitForSeconds(0.2f);
		if (!bossCaught)
		{
			Vector3 directionVector = base.transform.position - AttachPoint.gameObject.transform.position;
			directionVector.z = 0f;
			if (!bossCaught)
			{
				base.rigidbody.AddForce(Vector3.Normalize(directionVector) * 5000f);
			}
			else
			{
				base.rigidbody.AddForce(Vector3.Normalize(directionVector) * 35000f);
			}
			yield return new WaitForSeconds(0.7f);
			if (!bossCaught)
			{
				base.rigidbody.AddForce(Vector3.Normalize(directionVector) * 5000f);
				yield return new WaitForSeconds(0.7f);
				Object.Destroy(base.gameObject);
			}
			else
			{
				StartCoroutine(BackupPull(directionVector));
				base.rigidbody.AddForce(Vector3.Normalize(directionVector) * 35000f);
			}
		}
	}

	private IEnumerator AutoPull()
	{
		yield return new WaitForSeconds(PullWaitTime);
		pullFlag = true;
		Vector3 directionVector = base.transform.position - AttachPoint.gameObject.transform.position;
		directionVector.z = 0f;
		if (!bossCaught)
		{
			base.rigidbody.AddForce(Vector3.Normalize(directionVector) * 5000f);
		}
		else
		{
			base.rigidbody.AddForce(Vector3.Normalize(directionVector) * 35000f);
		}
		yield return new WaitForSeconds(0.7f);
		if (!bossCaught)
		{
			base.rigidbody.AddForce(Vector3.Normalize(directionVector) * 5000f);
			yield return new WaitForSeconds(0.7f);
			Object.Destroy(base.gameObject);
		}
		else
		{
			StartCoroutine(BackupPull(directionVector));
			base.rigidbody.AddForce(Vector3.Normalize(directionVector) * 35000f);
		}
	}

	private IEnumerator BackupPull(Vector3 directionVector)
	{
		yield return new WaitForSeconds(1f);
		ReleaseBoss();
		base.rigidbody.AddForce(Vector3.Normalize(directionVector) * 5000f);
	}
}
