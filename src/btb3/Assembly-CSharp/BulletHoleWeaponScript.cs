using System;
using UnityEngine;

public class BulletHoleWeaponScript : MonoBehaviour
{
	public delegate void RemoveBulletHole(int zitId);

	public int bulletHoleID;

	public GameObject bloodPS;

	public RemoveBulletHole removeBulletHole;

	public BossScript boss;

	private void Start()
	{
		GameObject gameObject = null;
		if (bloodPS != null)
		{
			gameObject = PlayScene.instance.InstantiateManagedGO(bloodPS, base.transform.position, Quaternion.identity);
		}
		if (gameObject != null)
		{
			gameObject.transform.parent = base.transform;
		}
		AutoDestroyObject component = GetComponent<AutoDestroyObject>();
		component.destroyObjectCall = (AutoDestroyObject.DestroyObjectCall)Delegate.Combine(component.destroyObjectCall, new AutoDestroyObject.DestroyObjectCall(DestroyObjectCallHandler));
	}

	public void DestroyObjectCallHandler()
	{
		try
		{
			removeBulletHole(bulletHoleID);
		}
		catch (Exception)
		{
		}
	}
}
