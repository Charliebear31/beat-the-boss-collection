using System.Collections;
using UnityEngine;

public class HighSchoolFrogJarScript : StageObjectScript
{
	public AudioClip JarLidOffSound;

	public AudioClip[] JarSwipeSound;

	public string jarClosedImageName;

	public string jarOpenImageName;

	public string jarOpen1ImageName;

	public string jarOpen2ImageName;

	public string jarOpen3ImageName;

	public GameObject frogPrefab;

	public Transform frogCreatePoint;

	public float frogRegenRate = 5f;

	protected int frogCount;

	protected bool jarOpen;

	protected override void Start()
	{
		base.Start();
		frogCount = 3;
		jarOpen = false;
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		base.ClickAction(iBeganPos, iCurrentPos);
		if (!jarOpen)
		{
			GHTool.PlaySound(JarLidOffSound, base.transform.position);
			GHTool.SwitchImageTo(base.gameObject, jarOpenImageName);
			jarOpen = true;
		}
	}

	protected override void SwipeAction(Vector2 iSwipeNormalizedDirection, float iSwipeForce)
	{
		if (jarOpen)
		{
			ThrowFrog(iSwipeNormalizedDirection, iSwipeForce);
		}
	}

	private void ThrowFrog(Vector2 iSwipeDirection, float iSwipeForce)
	{
		if (!(iSwipeForce > 0.01f))
		{
			return;
		}
		GHTool.PlaySound(JarSwipeSound, base.transform.position);
		if (!(frogPrefab != null))
		{
			return;
		}
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(frogPrefab);
		if (gameObject != null)
		{
			Vector3 position = frogCreatePoint.position;
			position.z = -0.54f;
			gameObject.transform.position = position;
			Vector3 force = iSwipeDirection * iSwipeForce * 1000f;
			if (force.x > 300f)
			{
				force.x = 300f;
			}
			if (force.y > 500f)
			{
				force.y = 500f;
			}
			Vector3 zero = Vector3.zero;
			zero.z = Random.value - 0.5f;
			zero *= 500f;
			gameObject.GetComponent<Rigidbody>().AddForce(force);
			gameObject.GetComponent<Rigidbody>().AddTorque(zero);
		}
	}

	protected void UpdateFrogSprite()
	{
	}

	protected IEnumerator DelayAddFrog(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
	}
}
