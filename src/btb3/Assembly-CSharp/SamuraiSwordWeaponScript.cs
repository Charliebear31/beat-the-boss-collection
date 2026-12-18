using UnityEngine;

public class SamuraiSwordWeaponScript : HeldLWFWeaponScript
{
	protected float serverLimbChance = 0.1f;

	protected override void OnTriggerEnter(Collider collider)
	{
		FoodWeaponScript component = collider.gameObject.GetComponent<FoodWeaponScript>();
		if (component != null && component.weaponID == WeaponID.Fruit)
		{
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia13, 1);
			component.DestroyWeapon();
		}
		if (!alreadyHit && collider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			alreadyHit = true;
			SendBossDamage(collider);
			SoundManager.instance.PlaySound(collideBossSounds, collider.gameObject);
			GameObject explosionPrefabOnBoss = GetExplosionPrefabOnBoss();
			DoExplosion(explosionPrefabOnBoss, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, collider.transform.position);
			if (collider.GetComponent<Rigidbody>() != null)
			{
				collider.GetComponent<Rigidbody>().AddForce((collider.transform.position - base.transform.position).normalized * 400f, ForceMode.Acceleration);
			}
			if (GameModel.isRatedR && Random.value < serverLimbChance)
			{
				PlayScene.instance.GetBoss().SeverBossLimb(collider.gameObject, Vector3.up * 100f, isRelativeForce: true);
			}
		}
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

	protected override void WeaponActiveHandler(bool isActive)
	{
		base.WeaponActiveHandler(isActive);
		if (isActive)
		{
			weaponInFrontOfBoss = !weaponInFrontOfBoss;
			Vector3 position = theTransform.position;
			position.z = ((!weaponInFrontOfBoss) ? (-0.48f) : (-0.54f));
			theTransform.position = position;
		}
	}
}
