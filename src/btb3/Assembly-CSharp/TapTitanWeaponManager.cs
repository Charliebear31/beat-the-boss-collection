using System;
using System.Collections;
using UnityEngine;

public class TapTitanWeaponManager : WeaponManager
{
	protected TapTitanWeaponScript tapTitanWeaponScript;

	protected override void Start()
	{
		StageHandler.stageChangedDelegate = (StageHandler.StageChangedDelegate)Delegate.Combine(StageHandler.stageChangedDelegate, new StageHandler.StageChangedDelegate(stageChangedHandler));
		base.Start();
	}

	protected override void OnDestroy()
	{
		StageHandler.stageChangedDelegate = (StageHandler.StageChangedDelegate)Delegate.Remove(StageHandler.stageChangedDelegate, new StageHandler.StageChangedDelegate(stageChangedHandler));
		base.OnDestroy();
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (iTouchType == TouchType.OnBegan)
		{
			if (tapTitanWeaponScript == null)
			{
				Vector3 newPosition = GetNewPosition(iEndedPos);
				tapTitanWeaponScript = CreateWeapon(iTouchedGO, iBeganPos, newPosition, launchForce, iTouchType) as TapTitanWeaponScript;
			}
			else
			{
				tapTitanWeaponScript.PlayerTap(iBeganPos);
			}
		}
	}

	protected void stageChangedHandler(StageID newStage)
	{
		if (tapTitanWeaponScript != null)
		{
			tapTitanWeaponScript.gameObject.transform.position = GetNewPosition(tapTitanWeaponScript.gameObject.transform.position);
		}
	}

	private Vector3 GetNewPosition(Vector3 titanPosition)
	{
		titanPosition.y = 0f - PlayScene.instance.mainCamera.orthographicSize;
		if (PlayScene.instance.GetCurrentStageID() == StageID.Tibet)
		{
			titanPosition.y += 0.15f;
		}
		return titanPosition;
	}

	protected override IEnumerator DestroyManagerSoon()
	{
		UnityEngine.Object.Destroy(tapTitanWeaponScript.gameObject);
		return base.DestroyManagerSoon();
	}
}
