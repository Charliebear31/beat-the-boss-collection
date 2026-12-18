using UnityEngine;

public class ArcadeLaserGunBeamColliderScript : MonoBehaviour
{
	public GameObject beamHitPS;

	protected bool collided;

	public AudioClip laserSound;

	protected virtual void Start()
	{
		if (laserSound != null)
		{
			GHTool.PlaySound(laserSound, base.transform.position);
		}
	}

	protected virtual void OnCollisionEnter(Collision iCollider)
	{
		if (!collided && iCollider.gameObject.tag == GHConst.TAG_BODY_PART && beamHitPS != null)
		{
			collided = true;
			PlayScene.instance.InstantiateManagedGO(beamHitPS, base.transform.position + new Vector3(0f, 0f, -0.01f), Quaternion.identity);
			PlayScene.instance.GetBoss().AttackBoss(6f, 2f, WoundID.Burn, WeaponID.None, iCollider.gameObject.GetComponent<BodyPart>());
			if (PlayScene.instance.GetCurrentStage().gameObject.GetComponent<ArcadeStageScript>() != null)
			{
				PlayScene.instance.GetCurrentStage().gameObject.GetComponent<ArcadeStageScript>().arcadeUpdateScore(1);
			}
		}
		Object.Destroy(base.gameObject);
	}
}
