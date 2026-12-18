using System.Collections;
using UnityEngine;

public class CandyShopSatoScript : MonoBehaviour
{
	public GameObject headGO;

	public GameObject bodyGO;

	public GameObject larmGO;

	public GameObject rarmGO;

	public GameObject lfootGO;

	public GameObject rfootGO;

	private Quaternion headRot;

	private Quaternion bodyRot;

	private Quaternion larmRot;

	private Quaternion rarmRot;

	private Quaternion lfootRot;

	private Quaternion rfootRot;

	private Vector3 headPos;

	private Vector3 bodyPos;

	private Vector3 larmPos;

	private Vector3 rarmPos;

	private Vector3 lfootPos;

	private Vector3 rfootPos;

	public float goodZ = 1.4f;

	public Vector3 hiddenPosition;

	public Vector3 inPosition;

	private bool isShowing;

	private void Awake()
	{
		headRot = headGO.transform.rotation;
		headPos = headGO.transform.localPosition;
		bodyRot = bodyGO.transform.rotation;
		bodyPos = bodyGO.transform.localPosition;
		larmRot = larmGO.transform.rotation;
		larmPos = larmGO.transform.localPosition;
		rarmRot = rarmGO.transform.rotation;
		rarmPos = rarmGO.transform.localPosition;
		rfootRot = rfootGO.transform.rotation;
		rfootPos = rfootGO.transform.localPosition;
		lfootRot = lfootGO.transform.rotation;
		lfootPos = lfootGO.transform.localPosition;
		headGO.collider.enabled = false;
		bodyGO.collider.enabled = false;
		larmGO.collider.enabled = false;
		rarmGO.collider.enabled = false;
		lfootGO.collider.enabled = false;
		rfootGO.collider.enabled = false;
		headGO.rigidbody.isKinematic = true;
		bodyGO.rigidbody.isKinematic = true;
		larmGO.rigidbody.isKinematic = true;
		rarmGO.rigidbody.isKinematic = true;
		lfootGO.rigidbody.isKinematic = true;
		rfootGO.rigidbody.isKinematic = true;
		base.transform.localPosition = hiddenPosition;
	}

	public void ShowSato()
	{
		if (!isShowing)
		{
			isShowing = true;
			StartCoroutine(MoveSatoIn());
		}
	}

	public void HideSato()
	{
		if (isShowing)
		{
			StartCoroutine(MoveSatoOut());
		}
	}

	private IEnumerator MoveSatoIn()
	{
		float speed = 2f;
		float acceleration = 20f;
		while (base.transform.localPosition.y <= inPosition.y)
		{
			base.transform.localPosition += Vector3.up * speed * Time.deltaTime;
			yield return null;
		}
		base.transform.localPosition = new Vector3(base.transform.localPosition.x, base.transform.localPosition.y, inPosition.z);
		while (base.transform.localPosition.y > inPosition.y)
		{
			speed -= acceleration * Time.deltaTime;
			base.transform.localPosition += Vector3.up * speed * Time.deltaTime;
			yield return null;
		}
		base.transform.localPosition = inPosition;
		EnableSato();
	}

	private IEnumerator MoveSatoOut()
	{
		DisableSato();
		float speed = 2f;
		float acceleration = 20f;
		while (base.transform.localPosition.y > hiddenPosition.y)
		{
			speed -= acceleration * Time.deltaTime;
			base.transform.localPosition += Vector3.up * speed * Time.deltaTime;
			if (speed < 0f)
			{
				base.transform.localPosition = new Vector3(base.transform.localPosition.x, base.transform.localPosition.y, hiddenPosition.z);
			}
			yield return null;
		}
		base.transform.localPosition = hiddenPosition;
		headGO.transform.rotation = headRot;
		headGO.transform.localPosition = headPos;
		bodyGO.transform.rotation = bodyRot;
		bodyGO.transform.localPosition = bodyPos;
		larmGO.transform.rotation = larmRot;
		larmGO.transform.localPosition = larmPos;
		rarmGO.transform.rotation = rarmRot;
		rarmGO.transform.localPosition = rarmPos;
		rfootGO.transform.rotation = rfootRot;
		rfootGO.transform.localPosition = rfootPos;
		lfootGO.transform.rotation = lfootRot;
		lfootGO.transform.localPosition = lfootPos;
		isShowing = false;
	}

	private void EnableSato()
	{
		headGO.collider.enabled = true;
		bodyGO.collider.enabled = true;
		larmGO.collider.enabled = true;
		rarmGO.collider.enabled = true;
		lfootGO.collider.enabled = true;
		rfootGO.collider.enabled = true;
		headGO.rigidbody.isKinematic = false;
		bodyGO.rigidbody.isKinematic = false;
		larmGO.rigidbody.isKinematic = false;
		rarmGO.rigidbody.isKinematic = false;
		lfootGO.rigidbody.isKinematic = false;
		rfootGO.rigidbody.isKinematic = false;
	}

	private void DisableSato()
	{
		headGO.collider.enabled = false;
		bodyGO.collider.enabled = false;
		larmGO.collider.enabled = false;
		rarmGO.collider.enabled = false;
		lfootGO.collider.enabled = false;
		rfootGO.collider.enabled = false;
		headGO.rigidbody.isKinematic = true;
		bodyGO.rigidbody.isKinematic = true;
		larmGO.rigidbody.isKinematic = true;
		rarmGO.rigidbody.isKinematic = true;
		lfootGO.rigidbody.isKinematic = true;
		rfootGO.rigidbody.isKinematic = true;
	}
}
