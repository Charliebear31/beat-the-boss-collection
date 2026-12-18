using UnityEngine;

public class MedusaWeaponManager : SlashWeaponManager
{
	protected AudioRepeatScript snakeSound;

	protected MedusaWeaponScript medusaWeaponScript;

	protected override void Start()
	{
		base.Start();
		snakeSound = GetComponent<AudioRepeatScript>();
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			if (slashWeaponScript == null)
			{
				slashWeaponScript = CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, launchForce, iTouchType) as SlashWeaponScript;
			}
			if (medusaWeaponScript == null)
			{
				medusaWeaponScript = slashWeaponScript.GetComponent<MedusaWeaponScript>();
			}
			if (slashWeaponScript != null)
			{
				Vector3 position = iEndedPos;
				position.z = ((!slashWeaponScript.weaponInFrontOfBoss) ? (-0.48f) : (-0.54f));
				slashWeaponScript.gameObject.transform.position = position;
				Transform bossHeadTransform = PlayScene.instance.GetBossHeadTransform();
				Vector3 vector = Vector3.zero;
				if (bossHeadTransform != null)
				{
					vector = bossHeadTransform.position;
				}
				Vector3 forward = iEndedPos - vector;
				Quaternion rotation = Quaternion.LookRotation(forward, Vector3.forward);
				rotation.x = 0f;
				rotation.y = 0f;
				slashWeaponScript.gameObject.transform.rotation = rotation;
				int num = 1;
				if (forward.x <= 0f)
				{
					num = -1;
				}
				Vector3 localScale = slashWeaponScript.gameObject.transform.localScale;
				slashWeaponScript.gameObject.transform.localScale = new Vector3((float)num * Mathf.Abs(localScale.x), localScale.y, localScale.z);
				if (medusaWeaponScript != null)
				{
					medusaWeaponScript.StartAnimation();
				}
				if (snakeSound != null && !snakeSound.IsPlaying())
				{
					snakeSound.StartLoop();
				}
			}
			break;
		case TouchType.OnMoved:
			if (slashWeaponScript != null)
			{
				slashWeaponScript.DoSlash(iTouchedGO, iBeganPos, iEndedPos);
			}
			break;
		case TouchType.OnEnded:
			if (slashWeaponScript != null)
			{
				slashWeaponScript.gameObject.transform.position = GHConst.POS_OFF_SCREEN;
				slashWeaponScript.DoneSlash();
			}
			if (medusaWeaponScript != null)
			{
				medusaWeaponScript.StopAnimation();
			}
			if (snakeSound != null && snakeSound.IsPlaying())
			{
				snakeSound.StopLoop();
			}
			break;
		}
	}
}
