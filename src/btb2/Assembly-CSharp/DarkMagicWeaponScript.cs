using UnityEngine;

public class DarkMagicWeaponScript : GrenadeWeaponScript
{
	protected float timeToChangeColor = 0.2f;

	private DarkMagicWeaponManager DarkMagicManager;

	private Color CHANGE_BOSS_COLOR_TO = new Color(16f / 51f, 16f / 51f, 16f / 51f, 1f);

	protected override void Start()
	{
		base.Start();
		DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, theTransform.position);
	}

	public void setWeaponManager(DarkMagicWeaponManager iWeaponManager)
	{
		DarkMagicManager = iWeaponManager;
	}

	public override void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		Vector3 position = iPosition;
		if (explosionPSInFrontOfBoss)
		{
			position.z = -0.54f;
		}
		if (explosionPrefab[base.weaponLevelInInt] != null)
		{
			Object.Instantiate(explosionPrefab[base.weaponLevelInInt], position, Quaternion.identity);
			if (explosionSounds.Length > 0)
			{
				GHTool.PlaySound(explosionSounds, base.transform.position);
			}
			if (explosionForce > 1f)
			{
				Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
				Collider[] array2 = array;
				foreach (Collider collider in array2)
				{
					if (!collider)
					{
						continue;
					}
					BodyPart component = collider.gameObject.GetComponent<BodyPart>();
					if (component != null)
					{
						if (component.bodyPartType == BodyPartType.Head)
						{
							SendBossDamage(component);
							if (Random.value < 0.4f)
							{
								PlayScene.instance.GetBoss().PlayPossessedAction();
							}
							if (DarkMagicManager != null && !PlayScene.instance.GetBoss().IsBossDead())
							{
								if (!DarkMagicManager.colorHasChanged())
								{
									PlayScene.instance.GetBoss().changeEntireBossColour(CHANGE_BOSS_COLOR_TO, timeToChangeColor, dontHealColourUntilNextDeath: true);
									DarkMagicManager.changeColorBack();
								}
								DarkMagicManager.updateHitTimeStamp();
							}
						}
						else if (GameModel.IsRatedR() && Random.value < chanceToSeverLimbsOnHit[base.weaponLevelInInt])
						{
							PlayScene.instance.GetBoss().SeverBossLimb(component.gameObject);
						}
					}
					if ((bool)collider.rigidbody)
					{
						collider.rigidbody.AddExplosionForce(iPower, iPosition, iRadius, iUpwardMult);
					}
					DetonateObject(collider.gameObject);
				}
			}
		}
		DestroyWeapon();
	}
}
