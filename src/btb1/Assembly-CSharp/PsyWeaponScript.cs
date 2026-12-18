using System.Collections;
using UnityEngine;

public class PsyWeaponScript : SlashWeaponScript
{
	public GameObject head;

	public GameObject leftHand;

	public GameObject leftFoot;

	public GameObject rightHand;

	public GameObject rightFoot;

	public GameObject body;

	public GameObject lyricsWeaponPrefab;

	public float[] lyricsWaitTime = new float[3] { 0.3f, 0.25f, 0.2f };

	protected float lyricsTimer = 0.5f;

	public int[] lyricsCount = new int[3] { 5, 8, 10 };

	protected int lyricsRemaining = 5;

	public float[] lyricsReloadTime = new float[3] { 1.3f, 1.25f, 1.2f };

	protected float lyricsReloadTimer = 1.5f;

	protected bool isRElaoding;

	public float[] destroyTime = new float[3] { 20f, 40f, 60f };

	protected float destroyTimer;

	protected bool isDestroying;

	protected override void Start()
	{
		base.Start();
		lyricsTimer = lyricsWaitTime[currentLevel];
		lyricsRemaining = lyricsCount[currentLevel];
		StartCoroutine(doHoppingDance(8));
	}

	protected override void Update()
	{
		base.Update();
		if (!isRElaoding && !isDestroying)
		{
			lyricsTimer -= Time.deltaTime;
			if (lyricsTimer <= 0f)
			{
				Vector3 position = head.transform.position;
				position.z -= 0.12f;
				position.y -= 0.3f;
				GameObject gameObject = Object.Instantiate(lyricsWeaponPrefab, position, Quaternion.identity) as GameObject;
				gameObject.GetComponent<PsyLyricsWeaponScript>().currentLevel = currentLevel;
				gameObject.GetComponent<PsyLyricsWeaponScript>().setRandomText();
				lyricsTimer = lyricsWaitTime[currentLevel];
				lyricsRemaining--;
				if (lyricsRemaining <= 0)
				{
					isRElaoding = true;
					lyricsReloadTimer = lyricsReloadTime[currentLevel];
				}
			}
		}
		else
		{
			lyricsReloadTimer -= Time.deltaTime;
			if (lyricsReloadTimer <= 0f)
			{
				isRElaoding = false;
				lyricsRemaining = lyricsCount[currentLevel];
			}
		}
		destroyTimer += Time.deltaTime;
		if (destroyTimer >= destroyTime[currentLevel] && !isDestroying)
		{
			StopAllCoroutines();
			StartCoroutine(DestroyMe());
		}
	}

	protected IEnumerator DestroyMe()
	{
		isDestroying = true;
		float moveIntoTime = 0.15f;
		yield return new WaitForSeconds(moveIntoTime);
		Object.Instantiate(prefabDestroyAnimation, base.transform.position + Vector3.forward * 0.1f, Quaternion.identity);
		GHUtility.RotateTo(rightHand, Vector3.forward * 40f, moveIntoTime);
		GHUtility.RotateTo(leftHand, Vector3.forward * 320f, moveIntoTime);
		Vector3 rightHandTargetLocalPos = new Vector3(0.44f, 0.29f, 0.03f);
		Vector3 leftHandTargetLocalPos = new Vector3(-0.44f, 0.29f, 0.05f);
		GHUtility.MoveBy(rightHand, rightHandTargetLocalPos - rightHand.transform.localPosition, moveIntoTime);
		GHUtility.MoveBy(leftHand, leftHandTargetLocalPos - leftHand.transform.localPosition, moveIntoTime);
		base.rigidbody.AddForce(Vector3.up * 250f, ForceMode.Acceleration);
		base.collider.isTrigger = true;
		AudioRepeat music = base.gameObject.GetComponent<AudioRepeat>();
		if (music != null)
		{
			music.isEnabled = false;
		}
		yield return new WaitForSeconds(2f);
		Object.Destroy(base.gameObject);
	}

	protected IEnumerator doHoppingDance(int iterations)
	{
		float moveIntoTime = 0.15f;
		GHUtility.RotateTo(rightHand, Vector3.forward * 220f, moveIntoTime);
		GHUtility.RotateTo(leftHand, Vector3.forward * 135f, moveIntoTime);
		Vector3 rightHandTargetLocalPos = new Vector3(0.14f, 0.02f, -0.03f);
		Vector3 leftHandTargetLocalPos = new Vector3(-0.14f, 0.02f, -0.05f);
		GHUtility.MoveBy(rightHand, rightHandTargetLocalPos - rightHand.transform.localPosition, moveIntoTime);
		GHUtility.MoveBy(leftHand, leftHandTargetLocalPos - leftHand.transform.localPosition, moveIntoTime);
		yield return new WaitForSeconds(0.01f + moveIntoTime);
		float moveTime = 0.22f;
		float armMoveAmount = 0.15f;
		float armRotateAmount = 30f;
		float bodyRotateAmount = 5f;
		float bodyUpAmount = 0.05f;
		float bodySideAmount = 0.02f;
		for (int i = 0; i < iterations; i++)
		{
			base.rigidbody.AddForce(Vector3.right * ((!(Random.value < 0.5f)) ? 1f : (-1f)) * 75f, ForceMode.Acceleration);
			if (i % 8 == 0 || i % 8 == 2 || i % 8 == 3 || i % 8 == 5)
			{
				GHUtility.MoveBy(leftFoot, Vector3.up * 0.1f + Vector3.back * 0.2f, moveTime);
				GHUtility.RotateBy(body, Vector3.forward * (0f - bodyRotateAmount), moveTime);
				GHUtility.MoveBy(body, Vector3.up * bodyUpAmount + Vector3.right * bodySideAmount, moveTime);
				GHUtility.MoveBy(head, Vector3.right * bodySideAmount, moveTime);
				GHUtility.MoveBy(rightHand, Vector3.up * armMoveAmount + Vector3.right * bodySideAmount, moveTime, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
				GHUtility.MoveBy(leftHand, Vector3.up * armMoveAmount + Vector3.right * bodySideAmount, moveTime, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
			}
			else
			{
				GHUtility.MoveBy(rightFoot, Vector3.up * 0.1f + Vector3.back * 0.2f, moveTime);
				GHUtility.RotateBy(body, Vector3.forward * bodyRotateAmount, moveTime);
				GHUtility.MoveBy(body, Vector3.up * bodyUpAmount + Vector3.right * (0f - bodySideAmount), moveTime);
				GHUtility.MoveBy(head, Vector3.right * (0f - bodySideAmount), moveTime);
				GHUtility.MoveBy(rightHand, Vector3.up * armMoveAmount + Vector3.right * (0f - bodySideAmount), moveTime, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
				GHUtility.MoveBy(leftHand, Vector3.up * armMoveAmount + Vector3.right * (0f - bodySideAmount), moveTime, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
			}
			GHUtility.RotateBy(rightHand, Vector3.left * armRotateAmount, moveTime);
			GHUtility.RotateBy(leftHand, Vector3.left * armRotateAmount, moveTime);
			yield return new WaitForSeconds(0.01f + moveTime);
			if (i % 8 == 0 || i % 8 == 2 || i % 8 == 3 || i % 8 == 5)
			{
				GHUtility.MoveBy(leftFoot, Vector3.up * -0.1f + Vector3.back * -0.2f, moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.RotateBy(body, Vector3.forward * bodyRotateAmount, moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.MoveBy(body, Vector3.up * (0f - bodyUpAmount) + Vector3.right * (0f - bodySideAmount), moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.MoveBy(head, Vector3.right * (0f - bodySideAmount), moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.MoveBy(rightHand, Vector3.up * (0f - armMoveAmount) + Vector3.right * (0f - bodySideAmount), moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.MoveBy(leftHand, Vector3.up * (0f - armMoveAmount) + Vector3.right * (0f - bodySideAmount), moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
			}
			else
			{
				GHUtility.MoveBy(rightFoot, Vector3.up * -0.1f + Vector3.back * -0.2f, moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.RotateBy(body, Vector3.forward * (0f - bodyRotateAmount), moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.MoveBy(body, Vector3.up * (0f - bodyUpAmount) + Vector3.right * bodySideAmount, moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.MoveBy(head, Vector3.right * bodySideAmount, moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.MoveBy(rightHand, Vector3.up * (0f - armMoveAmount) + Vector3.right * bodySideAmount, moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.MoveBy(leftHand, Vector3.up * (0f - armMoveAmount) + Vector3.right * bodySideAmount, moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
			}
			GHUtility.RotateBy(rightHand, Vector3.left * (0f - armRotateAmount), moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
			GHUtility.RotateBy(leftHand, Vector3.left * (0f - armRotateAmount), moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
			yield return new WaitForSeconds(0.01f + moveTime);
		}
		StartCoroutine(doHorseDance(iterations));
	}

	protected IEnumerator doHorseDance(int iterations)
	{
		float moveIntoTime = 0.15f;
		GHUtility.RotateTo(rightHand, Vector3.forward * 190f, moveIntoTime);
		GHUtility.RotateTo(leftHand, Vector3.forward * 290f, moveIntoTime);
		Vector3 rightHandTargetLocalPos = new Vector3(0.14f, 0.11f, -0.1f);
		Vector3 leftHandTargetLocalPos = new Vector3(-0.52f, 0.6f, -0.1f);
		GHUtility.MoveBy(rightHand, rightHandTargetLocalPos - rightHand.transform.localPosition, moveIntoTime);
		GHUtility.MoveBy(leftHand, leftHandTargetLocalPos - leftHand.transform.localPosition, moveIntoTime);
		yield return new WaitForSeconds(0.01f + moveIntoTime);
		float moveTime = 0.22f;
		float armMoveAmount = 0.15f;
		float armRotateAmount = 40f;
		float bodyRotateAmount = 5f;
		float bodyUpAmount = 0.05f;
		float bodySideAmount = 0.02f;
		for (int i = 0; i < iterations; i++)
		{
			base.rigidbody.AddForce(Vector3.right * ((!(Random.value < 0.5f)) ? 1f : (-1f)) * 75f, ForceMode.Acceleration);
			if (i % 8 == 0 || i % 8 == 2 || i % 8 == 3 || i % 8 == 5)
			{
				GHUtility.MoveBy(leftFoot, Vector3.up * 0.1f + Vector3.back * 0.2f, moveTime);
				GHUtility.RotateBy(body, Vector3.forward * (0f - bodyRotateAmount), moveTime);
				GHUtility.MoveBy(body, Vector3.up * bodyUpAmount + Vector3.right * bodySideAmount, moveTime);
				GHUtility.MoveBy(head, Vector3.right * bodySideAmount, moveTime);
				GHUtility.MoveBy(rightHand, Vector3.up * armMoveAmount * 0.3f + Vector3.right * bodySideAmount, moveTime, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
				GHUtility.MoveBy(leftHand, Vector3.up * (0f - armMoveAmount) + Vector3.right * bodySideAmount, moveTime, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
			}
			else
			{
				GHUtility.MoveBy(rightFoot, Vector3.up * 0.1f + Vector3.back * 0.2f, moveTime);
				GHUtility.RotateBy(body, Vector3.forward * bodyRotateAmount, moveTime);
				GHUtility.MoveBy(body, Vector3.up * bodyUpAmount + Vector3.right * (0f - bodySideAmount), moveTime);
				GHUtility.MoveBy(head, Vector3.right * (0f - bodySideAmount), moveTime);
				GHUtility.MoveBy(rightHand, Vector3.up * armMoveAmount * 0.3f + Vector3.right * (0f - bodySideAmount), moveTime, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
				GHUtility.MoveBy(leftHand, Vector3.up * (0f - armMoveAmount) + Vector3.right * (0f - bodySideAmount), moveTime, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
			}
			GHUtility.RotateBy(leftHand, Vector3.forward * armRotateAmount, moveTime);
			yield return new WaitForSeconds(0.01f + moveTime);
			if (i % 8 == 0 || i % 8 == 2 || i % 8 == 3 || i % 8 == 5)
			{
				GHUtility.MoveBy(leftFoot, Vector3.up * -0.1f + Vector3.back * -0.2f, moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.RotateBy(body, Vector3.forward * bodyRotateAmount, moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.MoveBy(body, Vector3.up * (0f - bodyUpAmount) + Vector3.right * (0f - bodySideAmount), moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.MoveBy(head, Vector3.right * (0f - bodySideAmount), moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.MoveBy(rightHand, Vector3.up * (0f - armMoveAmount) * 0.3f + Vector3.right * (0f - bodySideAmount), moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.MoveBy(leftHand, Vector3.up * armMoveAmount + Vector3.right * (0f - bodySideAmount), moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
			}
			else
			{
				GHUtility.MoveBy(rightFoot, Vector3.up * -0.1f + Vector3.back * -0.2f, moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.RotateBy(body, Vector3.forward * (0f - bodyRotateAmount), moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.MoveBy(body, Vector3.up * (0f - bodyUpAmount) + Vector3.right * bodySideAmount, moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.MoveBy(head, Vector3.right * bodySideAmount, moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.MoveBy(rightHand, Vector3.up * (0f - armMoveAmount) * 0.3f + Vector3.right * bodySideAmount, moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
				GHUtility.MoveBy(leftHand, Vector3.up * armMoveAmount + Vector3.right * bodySideAmount, moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
			}
			GHUtility.RotateBy(leftHand, Vector3.forward * (0f - armRotateAmount), moveTime, 0f, EZAnimation.EASING_TYPE.CubicIn, null, null);
			yield return new WaitForSeconds(0.01f + moveTime);
		}
		StartCoroutine(doHoppingDance(iterations));
	}
}
