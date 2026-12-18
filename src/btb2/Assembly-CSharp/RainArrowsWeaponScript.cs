using UnityEngine;

public class RainArrowsWeaponScript : ArrowWeaponScript
{
	protected override void Start()
	{
		base.Start();
		Vector3 position = base.transform.position;
		position.x += Random.Range(-0.4f, 0.4f);
		position.y = PlayScene.instance.getStageRoofY();
		base.transform.position = position;
		base.transform.rotation = Quaternion.identity;
		Vector3 eulerAngles = Quaternion.identity.eulerAngles;
		eulerAngles.x = -90f;
		eulerAngles.y = Random.Range(-90, 90);
		foreach (Transform item in base.transform)
		{
			GHTool.RotateTo(item.gameObject, eulerAngles, 0f);
		}
		base.rigidbody.velocity = new Vector3(0f, -5f, 0f);
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		Transform transform = iCollision.transform;
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (!hasAttached && willAttachToBoss)
			{
				hasAttached = true;
				hasStabbedBoss = true;
			}
			if (PlayScene.instance.IsBackWall(transform.position))
			{
			}
			base.OnCollisionEnter(iCollision);
			Vector3 position = base.transform.position;
			position.z += 0.1f;
			base.transform.position = position;
		}
		else if (iCollision.gameObject.tag == GHConst.TAG_WALL || doWallExplosionOnOthers)
		{
			if (!hasAttached && willAttachToWall && canCollideWall)
			{
				hasAttached = true;
				GHTool.PlaySound(collideWallSounds[0]);
			}
		}
		else if (!hasAttached && willAttachToWall && canCollideWall)
		{
			hasAttached = true;
			GHTool.PlaySound(collideWallSounds[0]);
		}
		if (hasAttached)
		{
			Object.Destroy(base.gameObject.rigidbody);
			theTransform.parent = iCollision.transform;
			Vector3 point = iCollision.contacts[iCollision.contacts.Length - 1].point;
			if (iCollision.gameObject.tag == GHConst.TAG_WALL)
			{
				float num = Random.Range(0.05f, 0.14f);
				point.y += num;
			}
			point.z += 0.03f;
			theTransform.position = point;
			theTransform.rotation = initialRotation;
			if (destroyColliderAfterStabbed)
			{
				base.gameObject.collider.enabled = false;
			}
		}
		if (destroyAfterExplosion)
		{
			DestroyWeapon();
		}
		if (!(iCollision.gameObject.tag == GHConst.TAG_WALL))
		{
			return;
		}
		float value = Random.value;
		if (value > 0.3f)
		{
			GHTool.SwitchImageTo(base.gameObject, alternateImageNames[0]);
			return;
		}
		GHTool.SwitchImageTo(base.gameObject, alternateImageNames[1]);
		if ((double)Random.value > 0.5)
		{
			Vector3 localScale = base.transform.localScale;
			localScale.x *= -1f;
			base.transform.localScale = localScale;
		}
	}
}
