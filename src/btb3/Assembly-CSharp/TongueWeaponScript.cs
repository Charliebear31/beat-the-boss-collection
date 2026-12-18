using UnityEngine;

public class TongueWeaponScript : HeldLWFWeaponScript
{
	public override void StartWeapon()
	{
		isStoppingAnimation = false;
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (boss != null)
		{
			Vector3 forward = theTransform.position - boss.body.transform.position;
			Quaternion rotation = Quaternion.LookRotation(forward, Vector3.forward);
			rotation.x = 0f;
			rotation.y = 0f;
			theTransform.rotation = rotation;
			if (rotation.eulerAngles.z > 180f)
			{
				theTransform.localScale = Vector3.one;
			}
			else
			{
				theTransform.localScale = new Vector3(-1f, 1f, 1f);
			}
		}
		if (isWeaponActive)
		{
			return;
		}
		isWeaponActive = true;
		if (lwfScript != null)
		{
			if (base.weaponLevelInInt == 0)
			{
				lwfScript.PlayAnimation(lwfScript.defaultAnimation, lwfScript.looped);
			}
			else
			{
				lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim1, lwfScript.looped);
			}
		}
		SoundManager.instance.PlaySound(creationSounds, base.gameObject);
	}
}
