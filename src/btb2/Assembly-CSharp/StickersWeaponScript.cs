using System.Collections;
using UnityEngine;

public class StickersWeaponScript : WeaponScript
{
	public float explosionDelay = 0.1f;

	public int basicImage = 3;

	public override void InitWeaponScript(GameObject iTouchedGO, Vector3 iWeaponPosition, WeaponLevel iWeaponLevel)
	{
		base.weaponLevelInInt = 0;
		if (iWeaponLevel == WeaponLevel.Maxed)
		{
			base.weaponLevelInInt = 1;
		}
		Vector3 position = iWeaponPosition;
		if (iTouchedGO != null && iTouchedGO.tag == GHConst.TAG_BODY_PART)
		{
			base.gameObject.transform.parent = iTouchedGO.transform;
			BodyPart component = iTouchedGO.GetComponent<BodyPart>();
			if (component != null)
			{
				SendBossDamage(component);
			}
			position.z = -0.54f;
			StartCoroutine(DoDelayedExplosion());
		}
		else
		{
			position.z = -0.48f;
		}
		theTransform.position = position;
		SetAlternateImage();
	}

	protected virtual IEnumerator DoDelayedExplosion()
	{
		yield return new WaitForSeconds(explosionDelay);
		GameObject explosionPrefab = GetExplosionPrefabOnBoss();
		DoExplosion(explosionPrefab, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
	}

	protected override void SetAlternateImage()
	{
		int num = alternateImageNames.Length;
		if (num <= 0)
		{
			return;
		}
		int num2 = 1;
		if (base.weaponLevelInInt < num2)
		{
			num = basicImage;
		}
		int num3 = Random.Range(0, num);
		tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
		if (component != null && num3 < alternateImageNames.Length && alternateImageNames[num3] != null && alternateImageNames[num3].Trim() != string.Empty)
		{
			int spriteIdByName = component.GetSpriteIdByName(alternateImageNames[num3]);
			if (spriteIdByName > 0)
			{
				component.spriteId = spriteIdByName;
				base.gameObject.name = base.gameObject.name + "_" + alternateImageNames[num3];
				alternateImageIndex = num3;
			}
		}
	}
}
