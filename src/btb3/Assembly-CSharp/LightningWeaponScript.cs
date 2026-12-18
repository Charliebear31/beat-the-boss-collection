using UnityEngine;

public class LightningWeaponScript : WeaponScript
{
	public GameObject lightningPS;

	public float[] electrifiedTime = new float[2] { 0.5f, 0.8f };

	private bool hasHitBoss;

	protected override void Start()
	{
		Vector3 position = theTransform.position;
		position.y = PlayScene.instance.getStageFloorY();
		if (explosionPSInFrontOfBoss)
		{
			position.z = -0.7f;
		}
		base.Start();
		PlayScene.instance.InstantiateManagedGO(lightningPS, position, Quaternion.identity);
		PlayScene.instance.mainCameraScript.shakeCamera(0.115f, 0.015f);
	}

	public void OnTriggerEnter(Collider iCollider)
	{
		MonoBehaviour.print("TriggerEnter");
		GameObject gameObject = null;
		bool flag = false;
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasHitBoss)
		{
			gameObject = GetExplosionPrefabOnBoss();
			SoundManager.instance.PlaySound(collideBossSounds, base.gameObject.transform.position);
			SendBossDamage(iCollider);
			PlayScene.instance.GetBoss().PlayElectrifiedAction(electrifiedTime[base.weaponLevelInInt]);
		}
		else if (iCollider.gameObject.name == "Floor")
		{
			gameObject = GetExplosionPrefabOnWall();
			SoundManager.instance.PlaySound(collideWallSounds, base.gameObject.transform.position);
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.gameObject.transform.position);
			if (remainPrefabs.Length > 0)
			{
				CreateRemains(iCollider.gameObject, iCollider.transform.position, remainPrefabs[0]);
			}
			DestroyWeapon();
		}
	}

	protected override void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		Vector3 iPosition2 = iPosition;
		if (explosionPSInFrontOfBoss)
		{
			iPosition2.z = -0.7f;
		}
		if (iExplosionPrefab != null)
		{
			PlayScene.instance.InstantiateManagedGO(iExplosionPrefab, iPosition2, Quaternion.identity);
		}
		SoundManager.instance.PlaySound(explosionSounds, iPosition);
		AddForceAndTorqueLightning(iForce, iTorque, iRadius, iUpwardMult, iPosition);
	}

	protected void AddForceAndTorqueLightning(float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		if (!(iForce > 0.1f) && !(iTorque > 0.1f))
		{
			return;
		}
		Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if (!(collider == null) && !(collider == GetComponent<Collider>()))
			{
				if (canDetonateOtherObject)
				{
					DetonateObject(collider.gameObject);
				}
				if (collider.GetComponent<Rigidbody>() != null)
				{
					collider.GetComponent<Rigidbody>().AddTorque(0f, 0f, iTorque);
					collider.GetComponent<Rigidbody>().AddExplosionForce(iForce, iPosition, iRadius, iUpwardMult);
				}
			}
		}
	}
}
