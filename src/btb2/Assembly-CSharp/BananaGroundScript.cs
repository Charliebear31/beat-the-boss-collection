using UnityEngine;

public class BananaGroundScript : WeaponScript
{
	public float bossForceUp = 100f;

	public float bossTorqueZ = 100f;

	protected Transform newBossTran;

	protected override void Start()
	{
		base.Start();
		newBossTran = PlayScene.instance.GetBossBodyTransform();
		if (Random.value > 0.5f)
		{
			Vector3 localScale = base.gameObject.transform.localScale;
			localScale.x = 0f - localScale.x;
			base.gameObject.transform.localScale = localScale;
		}
	}

	public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		base.WeaponAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		base.OnCollisionEnter(collision);
		if (!(collision.gameObject.tag == GHConst.TAG_BODY_PART) || base.gameObject.GetComponent<DraggableObject>().isBeingDragged)
		{
			return;
		}
		if (!BananaWeaponManager.bossSlipping)
		{
			BananaWeaponManager.bossSlipping = true;
			float num = 0f - newBossTran.rigidbody.velocity.y;
			if (num < 1f)
			{
				num = 1f;
			}
			float y = bossForceUp * num;
			float num2 = bossTorqueZ * (2f * num);
			if (newBossTran.rigidbody.angularVelocity.z < 0f)
			{
				num2 = 0f - num2;
			}
			SendBossDamage(collision);
			newBossTran.rigidbody.AddForce(0f, y, 0f);
			newBossTran.rigidbody.AddTorque(0f, 0f, num2);
		}
		GameObject gameObject = null;
		gameObject = explosionPSOnBossPrefab[base.weaponLevelInInt];
		Vector3 position = theTransform.position;
		position.z = -0.7f;
		if (gameObject != null)
		{
			PlayScene.instance.InstantiateManagedGO(gameObject, position, Quaternion.identity);
		}
		GHTool.PlaySound(collideBossSounds, newBossTran.position);
		DestroyWeapon();
	}
}
