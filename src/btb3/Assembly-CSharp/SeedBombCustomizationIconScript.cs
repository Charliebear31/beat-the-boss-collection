using System.Collections;
using UnityEngine;

public class SeedBombCustomizationIconScript : WeaponCustomizationIconScript
{
	public GameObject SeedBombLeft;

	public GameObject SeedBombRight;

	public GameObject SeedBombTop;

	public GameObject SeedBombBottom;

	public GameObject SeedBombCenter;

	public GameObject SeedBombFull;

	public Transform SeedBombLeftPosition;

	public Transform SeedBombRightPosition;

	public Transform SeedBombTopPosition;

	public Transform SeedBombBottomPosition;

	public Transform SeedBombCenterPosition;

	protected Vector3 SeedBombLeftInitPosition;

	protected Vector3 SeedBombRightInitPosition;

	protected Vector3 SeedBombTopInitPosition;

	protected Vector3 SeedBombBottomInitPosition;

	protected Vector3 SeedBombCenterInitPosition;

	public float SeedBombLeftRotation;

	public float SeedBombRightRotation;

	public float SeedBombTopRotation;

	public float SeedBombBottomRotation;

	public float SeedBombCenterRotation;

	public float movePartTime = 1f;

	public float holdTime = 1f;

	protected override void Start()
	{
		base.Start();
		if (SeedBombLeft != null && SeedBombRight != null && SeedBombTop != null && SeedBombBottom != null && SeedBombCenter != null)
		{
			SeedBombLeftInitPosition = SeedBombLeft.transform.localPosition;
			SeedBombRightInitPosition = SeedBombRight.transform.localPosition;
			SeedBombTopInitPosition = SeedBombTop.transform.localPosition;
			SeedBombBottomInitPosition = SeedBombBottom.transform.localPosition;
			SeedBombCenterInitPosition = SeedBombCenter.transform.localPosition;
			SeedBombLeft.SetActive(value: false);
			SeedBombRight.SetActive(value: false);
			SeedBombTop.SetActive(value: false);
			SeedBombBottom.SetActive(value: false);
			SeedBombCenter.SetActive(value: false);
		}
		StartCoroutine(MoveBomb());
	}

	protected virtual IEnumerator MoveBomb()
	{
		while (true)
		{
			yield return new WaitForSeconds(holdTime);
			if (SeedBombFull != null)
			{
				SeedBombFull.SetActive(value: false);
			}
			if (SeedBombLeft != null && SeedBombRight != null && SeedBombTop != null && SeedBombBottom != null && SeedBombCenter != null)
			{
				SeedBombLeft.SetActive(value: true);
				SeedBombRight.SetActive(value: true);
				SeedBombTop.SetActive(value: true);
				SeedBombBottom.SetActive(value: true);
				SeedBombCenter.SetActive(value: true);
				StartCoroutine(MoveBombPart(SeedBombLeft, SeedBombLeftPosition, SeedBombLeftRotation, movePartTime));
				StartCoroutine(MoveBombPart(SeedBombRight, SeedBombRightPosition, SeedBombRightRotation, movePartTime));
				StartCoroutine(MoveBombPart(SeedBombTop, SeedBombTopPosition, SeedBombTopRotation, movePartTime));
				StartCoroutine(MoveBombPart(SeedBombBottom, SeedBombBottomPosition, SeedBombBottomRotation, movePartTime));
				StartCoroutine(MoveBombPart(SeedBombCenter, SeedBombCenterPosition, SeedBombCenterRotation, movePartTime));
			}
			yield return new WaitForSeconds(movePartTime);
			ResetBomb();
		}
	}

	protected virtual IEnumerator MoveBombPart(GameObject bombPart, Transform newPosTransform, float newRotationDegree, float moveTime)
	{
		if (bombPart != null)
		{
			_ = Vector3.zero;
			if (newPosTransform != null)
			{
				Vector3 localPosition = newPosTransform.localPosition;
				_ = localPosition - bombPart.transform.localPosition;
				localPosition = newPosTransform.position;
				Vector3 iPosition = localPosition - bombPart.transform.position;
				GHTool.MoveBy(bombPart, iPosition, moveTime);
			}
			if (newRotationDegree != 0f)
			{
				GHTool.RotateBy(bombPart, new Vector3(0f, 0f, newRotationDegree), moveTime);
			}
		}
		yield return new WaitForSeconds(moveTime);
	}

	protected virtual void ResetBomb()
	{
		SeedBombLeft.transform.localPosition = SeedBombLeftInitPosition;
		SeedBombRight.transform.localPosition = SeedBombRightInitPosition;
		SeedBombTop.transform.localPosition = SeedBombTopInitPosition;
		SeedBombBottom.transform.localPosition = SeedBombBottomInitPosition;
		SeedBombCenter.transform.localPosition = SeedBombCenterInitPosition;
		SeedBombLeft.transform.rotation = Quaternion.identity;
		SeedBombRight.transform.rotation = Quaternion.identity;
		SeedBombTop.transform.rotation = Quaternion.identity;
		SeedBombBottom.transform.rotation = Quaternion.identity;
		SeedBombCenter.transform.rotation = Quaternion.identity;
		SeedBombLeft.SetActive(value: false);
		SeedBombRight.SetActive(value: false);
		SeedBombTop.SetActive(value: false);
		SeedBombBottom.SetActive(value: false);
		SeedBombCenter.SetActive(value: false);
		SeedBombFull.SetActive(value: true);
	}
}
