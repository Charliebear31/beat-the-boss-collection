using System.Collections;
using UnityEngine;

public class SkeletonHandScript : StageObjectScript
{
	public float hideTime = 15f;

	public float hideTimeVariance = 5f;

	public float upTime = 10f;

	public float upTimeVariance = 2f;

	protected float upTimer = 5f;

	public float moveDistance = 0.35f;

	public float moveTime = 0.4f;

	public GameObject[] fingers;

	public tk2dSprite mySprite;

	public GameObject fingerMissilePrefab;

	public float fingerLaunchForce = 300f;

	protected bool isUnderground = true;

	protected override void Start()
	{
		base.Start();
		setFingerImages("SkeletonFingerMissileClenched");
		base.collider.enabled = false;
		StartCoroutine(MoveHandUp());
	}

	protected override void Update()
	{
		base.Update();
		if (!isUnderground)
		{
			upTimer -= Time.deltaTime;
			if (upTimer <= 0f)
			{
				StartCoroutine(MoveHandDown());
			}
		}
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		if (!isUnderground && fingerMissilePrefab != null)
		{
			GameObject[] array = fingers;
			foreach (GameObject gameObject in array)
			{
				Vector3 position = gameObject.transform.position;
				position.z = -0.48f;
				GameObject gameObject2 = WeaponManagerHandler.InstantiateWeapon(fingerMissilePrefab, position);
				gameObject2.transform.rotation = gameObject.transform.rotation;
				gameObject2.GetComponent<ArrowWeaponScript>().InitWeaponScript(position, 1);
				gameObject2.rigidbody.AddForce(gameObject.transform.rotation * Vector3.up * fingerLaunchForce, ForceMode.Acceleration);
				gameObject.GetComponent<tk2dSprite>().color = Vector4.zero;
			}
			upTimer = 0f;
		}
	}

	protected IEnumerator MoveHandUp()
	{
		yield return new WaitForSeconds(hideTime + (Random.value - 0.5f) * 2f * hideTimeVariance);
		GameObject[] array = fingers;
		foreach (GameObject finger in array)
		{
			finger.GetComponent<tk2dSprite>().color = Color.white;
		}
		fingers[0].GetComponent<tk2dSprite>().color = Vector4.zero;
		GHTool.MoveBy(base.gameObject, Vector3.up * moveDistance / 2f, moveTime / 2f);
		yield return new WaitForSeconds(moveTime / 2f);
		mySprite.color = Color.white;
		fingers[0].GetComponent<tk2dSprite>().color = Color.white;
		GHTool.MoveBy(base.gameObject, Vector3.up * moveDistance / 2f, moveTime / 2f);
		yield return new WaitForSeconds(moveTime / 2f);
		setFingerImages("SkeletonFingerMissile");
		isUnderground = false;
		base.collider.enabled = true;
		upTimer = upTime + (Random.value - 0.5f) * 2f * upTimeVariance;
	}

	protected IEnumerator MoveHandDown()
	{
		setFingerImages("SkeletonFingerMissileClenched");
		isUnderground = true;
		base.collider.enabled = false;
		GHTool.MoveBy(base.gameObject, Vector3.down * moveDistance / 2f, moveTime / 2f);
		yield return new WaitForSeconds(moveTime / 2f);
		mySprite.color = Vector4.zero;
		fingers[0].GetComponent<tk2dSprite>().color = Vector4.zero;
		GHTool.MoveBy(base.gameObject, Vector3.down * moveDistance / 2f, moveTime / 2f);
		yield return new WaitForSeconds(moveTime / 2f);
		GameObject[] array = fingers;
		foreach (GameObject finger in array)
		{
			finger.GetComponent<tk2dSprite>().color = Vector4.zero;
		}
		StartCoroutine(MoveHandUp());
	}

	protected void setFingerImages(string spriteName)
	{
		GameObject[] array = fingers;
		foreach (GameObject gameObject in array)
		{
			gameObject.GetComponent<tk2dSprite>().spriteId = gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName(spriteName);
		}
	}
}
