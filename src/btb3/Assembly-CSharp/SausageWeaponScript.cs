using UnityEngine;

public class SausageWeaponScript : HeldLWFWeaponScript
{
	public AudioClip[] sausageSound;

	protected override void OnTriggerEnter(Collider collider)
	{
		base.OnTriggerEnter(collider);
		SoundManager.instance.PlaySound(sausageSound);
	}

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
			float value = Random.value;
			WeaponLWFSprite.Animations animation;
			if (value < 0.2f)
			{
				animation = WeaponLWFSprite.Animations.Anim1;
				weaponInFrontOfBoss = false;
			}
			else if (value < 0.4f)
			{
				animation = WeaponLWFSprite.Animations.Anim2;
				weaponInFrontOfBoss = true;
			}
			else if (value < 0.6f)
			{
				animation = WeaponLWFSprite.Animations.Anim3;
				weaponInFrontOfBoss = true;
			}
			else if (value < 0.8f)
			{
				animation = WeaponLWFSprite.Animations.Anim4;
				weaponInFrontOfBoss = true;
			}
			else
			{
				animation = WeaponLWFSprite.Animations.Anim5;
				weaponInFrontOfBoss = true;
			}
			if (lwfScript != null)
			{
				lwfScript.PlayAnimation(animation, lwfScript.looped);
			}
			SoundManager.instance.PlaySound(creationSounds, base.gameObject);
		}
	}
}
