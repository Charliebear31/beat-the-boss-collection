using UnityEngine;

public class CrayonWeaponScript : ArrowMultiColouredWeaponScript
{
	protected override void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		Vector3 iPosition2 = iPosition;
		if (explosionPSInFrontOfBoss)
		{
			iPosition2.z = -0.7f;
		}
		if (iExplosionPrefab != null)
		{
			GameObject gameObject = PlayScene.instance.InstantiateManagedGO(iExplosionPrefab, iPosition2, base.transform.rotation);
			if (gameObject.GetComponent<ParticleSystem>() != null)
			{
				gameObject.GetComponent<ParticleSystem>().startColor = myColor;
			}
		}
		GHTool.PlaySound(explosionSounds, iPosition);
		AddForceAndTorque(iForce, iTorque, iRadius, iUpwardMult, iPosition);
	}
}
