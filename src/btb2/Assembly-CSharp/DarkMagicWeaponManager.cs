using System.Collections;
using UnityEngine;

public class DarkMagicWeaponManager : WeaponManager
{
	protected float TimeBeforeChangingBack = 3f;

	protected float TimeToChangeBack = 0.5f;

	private bool changingColor;

	private float lastHitTimeStamp;

	private Color COLOR_ORIGINAL = new Color(1f, 1f, 1f, 1f);

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		DarkMagicWeaponScript darkMagicWeaponScript = base.CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, iLaunchForce, iTouchType) as DarkMagicWeaponScript;
		if (darkMagicWeaponScript != null)
		{
			darkMagicWeaponScript.setWeaponManager(this);
		}
		return darkMagicWeaponScript;
	}

	protected IEnumerator ChangeColorBack()
	{
		changingColor = true;
		while (true)
		{
			yield return new WaitForSeconds(1f);
			if (Time.time - lastHitTimeStamp > TimeBeforeChangingBack)
			{
				break;
			}
			if (PlayScene.instance.GetBoss().head.GetBodyPartSprite().color == COLOR_ORIGINAL)
			{
				changingColor = false;
			}
		}
		PlayScene.instance.GetBoss().changeEntireBossColour(COLOR_ORIGINAL, TimeToChangeBack, dontHealColourUntilNextDeath: true);
		yield return new WaitForSeconds(TimeToChangeBack);
		changingColor = false;
	}

	public override void DeselectWeaponManager()
	{
		base.DeselectWeaponManager();
		if (PlayScene.instance.GetBoss() != null)
		{
			PlayScene.instance.GetBoss().changeEntireBossColour(COLOR_ORIGINAL, 1f, dontHealColourUntilNextDeath: true);
		}
	}

	public void updateHitTimeStamp()
	{
		lastHitTimeStamp = Time.time;
	}

	public void changeColorBack()
	{
		StartCoroutine(ChangeColorBack());
	}

	public bool colorHasChanged()
	{
		return changingColor;
	}
}
