using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class C4WeaponManager : WeaponManager
{
	public Vector3 initialPosition = new Vector3(1.2f, -0.8f, -5f);

	public Vector3 initialPositionIpad = new Vector3(1.2f, -1.1f, -5f);

	public tk2dButton Trigger;

	public Collider NoBombZone;

	public float explosionGap = 0.3f;

	public tk2dSprite antenna;

	protected List<C4WeaponScript> bombs = new List<C4WeaponScript>();

	protected int bombIndex;

	private bool exploding;

	protected override void Awake()
	{
		base.Awake();
		Trigger.ButtonPressedEvent += TriggerPressed;
		Trigger.viewCamera = PlayScene.instance.mainCamera;
	}

	protected override void Start()
	{
		base.Start();
		base.transform.position = GetInitialPosition();
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		if (NoBombZone.bounds.Contains(iEndedPos))
		{
			return null;
		}
		if (exploding)
		{
			return null;
		}
		return base.CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, iLaunchForce, iTouchType);
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		bombs.Add((C4WeaponScript)iWeaponScript);
		iWeaponScript.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(iWeaponScript.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(RemoveBombFromSet));
	}

	private void RemoveBombFromSet(WeaponScript iWeaponScript)
	{
		bombs.Remove((C4WeaponScript)iWeaponScript);
	}

	private void TriggerPressed(tk2dButton iButton)
	{
		StartCoroutine(TriggerBombsInSequence());
	}

	private IEnumerator TriggerBombsInSequence()
	{
		exploding = true;
		if (antenna != null)
		{
			antenna.SetSprite("C4TriggerAntennaOn");
		}
		C4WeaponScript[] allBombs = new C4WeaponScript[bombs.Count];
		bombs.CopyTo(allBombs);
		C4WeaponScript[] array = allBombs;
		foreach (C4WeaponScript bomb in array)
		{
			if (bomb != null)
			{
				bomb.Explode();
				yield return new WaitForSeconds(explosionGap);
			}
		}
		if (antenna != null)
		{
			antenna.SetSprite("C4TriggerAntennaOff");
		}
		exploding = false;
		CheckAndDestroyWeaponManager();
	}

	protected new virtual IEnumerator DestroyManagerSoon()
	{
		yield return new WaitForSeconds(0.5f);
		if (base.gameObject != null)
		{
			CheckAndDestroyWeaponManager();
		}
	}

	protected override void OnDestroy()
	{
		C4WeaponScript[] array = new C4WeaponScript[bombs.Count];
		bombs.CopyTo(array);
		C4WeaponScript[] array2 = array;
		foreach (C4WeaponScript c4WeaponScript in array2)
		{
			if (c4WeaponScript != null)
			{
				c4WeaponScript.Explode();
			}
		}
		base.OnDestroy();
	}

	protected Vector3 GetInitialPosition()
	{
		if (GameModel.IsIPad())
		{
			return initialPositionIpad;
		}
		return initialPosition;
	}
}
