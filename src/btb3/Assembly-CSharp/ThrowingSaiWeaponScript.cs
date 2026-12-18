using UnityEngine;

public class ThrowingSaiWeaponScript : ThrowingKnifeWeaponScript
{
	public string saiBloodImage = "Sai_blood";

	protected override void OnCollisionEnter(Collision iCollision)
	{
		Transform transform = iCollision.transform;
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (!hasAttached && willAttachToBoss)
			{
				hasAttached = true;
				hasStabbedBoss = true;
				if (base.weaponLevelInInt == 1)
				{
					tk2dSprite[] componentsInChildren = base.gameObject.GetComponentsInChildren<tk2dSprite>();
					componentsInChildren[0].SetSprite(saiBloodImage);
					componentsInChildren[1].SetSprite(saiBloodImage + "_gradient");
					weaponCustomizationSprites[0].SetSkin(currentSkin);
				}
			}
			if (PlayScene.instance.IsBackWall(transform.position))
			{
			}
			base.OnCollisionEnter(iCollision);
		}
		else if (iCollision.gameObject.tag == GHConst.TAG_WALL || doWallExplosionOnOthers)
		{
			if (!hasAttached && willAttachToWall && canCollideWall)
			{
				hasAttached = true;
			}
		}
		else if (!hasAttached && willAttachToWall && canCollideWall)
		{
			hasAttached = true;
		}
		if (hasAttached)
		{
			Object.Destroy(base.gameObject.GetComponent<Rigidbody>());
			theTransform.parent = iCollision.transform;
			Vector3 localPosition = theTransform.localPosition;
			if (weaponInFrontOfBoss)
			{
				localPosition.z = -0.54f;
			}
			else
			{
				localPosition.z = 0.54f;
			}
			theTransform.localPosition = localPosition;
			theTransform.rotation = initialRotation;
			if (destroyColliderAfterStabbed)
			{
				base.gameObject.GetComponent<Collider>().enabled = false;
			}
		}
	}
}
