using UnityEngine;

public class PillowWeaponScript : HeldLWFWeaponScript
{
	protected bool didLastSlapHit;

	protected WeaponLWFSprite.Animations lastAnimation = WeaponLWFSprite.Animations.None;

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
		if (!isWeaponActive)
		{
			isWeaponActive = true;
			didLastSlapHit = false;
			WeaponLWFSprite.Animations animations = WeaponLWFSprite.Animations.Anim0;
			if (lastAnimation == WeaponLWFSprite.Animations.Anim0)
			{
				animations = WeaponLWFSprite.Animations.Anim1;
				weaponInFrontOfBoss = true;
			}
			else
			{
				animations = WeaponLWFSprite.Animations.Anim0;
				weaponInFrontOfBoss = false;
			}
			lastAnimation = animations;
			lwfScript.PlayAnimation(animations, loop: false);
			SoundManager.instance.PlaySound(creationSounds, base.gameObject);
		}
	}
}
