using System.Collections;
using UnityEngine;

public class PlungerRope : MonoBehaviour
{
	public GameObject ropePart;

	public GameObject Plunger;

	public GameObject ropeSpot;

	private GameObject anchorJoint;

	private GameObject bossRef;

	private bool hasSpawned;

	private bool hasPulled;

	private bool isTugger;

	public bool isFirstRope;

	private double updateTime = 0.02;

	private double timestamp;

	public int count = 2;

	public float pushForce = 500f;

	private void Start()
	{
		if (!hasSpawned && count > 0)
		{
			GameObject gameObject = Object.Instantiate(ropePart, ropeSpot.transform.position, Quaternion.identity) as GameObject;
			gameObject.transform.rotation = base.gameObject.transform.rotation;
			gameObject.GetComponent<HingeJoint>().connectedBody = GetComponent<Rigidbody>();
			gameObject.GetComponent<PlungerRope>().Plunger = Plunger;
			gameObject.gameObject.GetComponent<PlungerRope>().count = count - 1;
			if (isFirstRope)
			{
				Plunger.GetComponent<PlungerWeaponScript>().MasterRope = gameObject.gameObject;
			}
			if (count - 1 == 0)
			{
				Plunger.GetComponent<PlungerWeaponScript>().Tugger = base.gameObject;
				Plunger.GetComponent<PlungerWeaponScript>().Anchor = gameObject.gameObject;
				anchorJoint = gameObject.gameObject;
				StartCoroutine(HoldAnchor());
				StartCoroutine(AutoPull());
				bossRef = GameController.instance.currentBossRef.head.gameObject;
				isTugger = true;
			}
			else
			{
				gameObject.transform.parent = base.gameObject.transform;
			}
			hasSpawned = true;
		}
	}

	private void Update()
	{
		if (isTugger && (double)Time.fixedTime - timestamp > updateTime)
		{
			timestamp = Time.time;
			if (bossRef.gameObject != null && (base.gameObject.transform.position - bossRef.gameObject.transform.position).sqrMagnitude < 70f && !anchorJoint.GetComponent<Rigidbody>().isKinematic)
			{
				anchorJoint.GetComponent<Collider>().enabled = false;
				anchorJoint.GetComponent<Rigidbody>().velocity = Vector3.zero;
				anchorJoint.GetComponent<Rigidbody>().angularVelocity = Vector3.zero;
				anchorJoint.GetComponent<Rigidbody>().inertiaTensorRotation = Quaternion.identity;
				anchorJoint.GetComponent<Rigidbody>().inertiaTensor = Vector3.zero;
				anchorJoint.GetComponent<Rigidbody>().isKinematic = true;
			}
		}
	}

	private IEnumerator HoldAnchor()
	{
		yield return new WaitForSeconds(0.8f);
		if (!anchorJoint.GetComponent<Rigidbody>().isKinematic)
		{
			anchorJoint.GetComponent<Collider>().enabled = false;
			anchorJoint.GetComponent<Rigidbody>().velocity = Vector3.zero;
			anchorJoint.GetComponent<Rigidbody>().angularVelocity = Vector3.zero;
			anchorJoint.GetComponent<Rigidbody>().inertiaTensorRotation = Quaternion.identity;
			anchorJoint.GetComponent<Rigidbody>().inertiaTensor = Vector3.zero;
			anchorJoint.GetComponent<Rigidbody>().isKinematic = true;
		}
	}

	private IEnumerator AutoPull()
	{
		yield return new WaitForSeconds(1f);
		if (!hasPulled)
		{
			anchorJoint.rigidbody.isKinematic = false;
			if (!Plunger.GetComponent<PlungerWeaponScript>().bossCaught)
			{
				Plunger.GetComponent<Collider>().isTrigger = true;
			}
			Vector3 directionVector = anchorJoint.transform.position - base.gameObject.transform.position;
			directionVector.z = 0f;
			if (!Plunger.GetComponent<PlungerWeaponScript>().bossCaught)
			{
				base.rigidbody.AddForce(Vector3.Normalize(directionVector) * 38000f);
			}
			else
			{
				base.rigidbody.AddForce(Vector3.Normalize(directionVector) * 63000f);
			}
			yield return new WaitForSeconds(0.7f);
			if (!Plunger.GetComponent<PlungerWeaponScript>().bossCaught)
			{
				base.rigidbody.AddForce(Vector3.Normalize(directionVector) * 28000f);
				yield return new WaitForSeconds(0.7f);
				Object.Destroy(Plunger.gameObject);
			}
			else
			{
				StartCoroutine(BackupPull(directionVector));
				base.rigidbody.AddForce(Vector3.Normalize(directionVector) * 43000f);
			}
		}
	}

	private IEnumerator BackupPull(Vector3 directionVector)
	{
		yield return new WaitForSeconds(1f);
		Plunger.GetComponent<PlungerWeaponScript>().ReleaseBoss();
		base.rigidbody.AddForce(Vector3.Normalize(directionVector) * 53000f);
	}
}
