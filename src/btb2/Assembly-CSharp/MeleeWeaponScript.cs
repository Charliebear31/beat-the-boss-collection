using System.Collections;
using UnityEngine;

public class MeleeWeaponScript : WeaponScript
{
	public float hitCoolDownTime = 0.5f;

	public float hitBossVelocitySquare = 5f;

	public float hitWallVelocitySquare = 0.5f;

	protected bool hasCollidedBoss;

	public GameObject dragger;

	protected DraggableObject dragScript;

	public Collider wallCollider;

	private float minimumYPOS = -5f;

	protected override void Start()
	{
		base.Start();
		if (dragger != null)
		{
			dragScript = dragger.GetComponent<DraggableObject>();
		}
		else
		{
			Debug.LogError(string.Concat(weaponID, " HAS NO DRAGGER!"));
		}
		minimumYPOS = PlayScene.instance.getStageFloorY() - 2f;
	}

	protected override void Update()
	{
		base.Update();
		if (wallCollider != null && dragScript != null)
		{
			wallCollider.enabled = !dragScript.isBeingDragged;
		}
		if (theTransform.position.y < minimumYPOS && weaponID != WeaponID.ThorsHammer)
		{
			Vector3 position = PlayScene.instance.GetCurrentStage().transform.position;
			position.z = theTransform.position.z;
			theTransform.position = position;
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		float sqrMagnitude = base.gameObject.rigidbody.velocity.sqrMagnitude;
		GameObject gameObject = null;
		if (!hasCollidedBoss && iCollision.gameObject.tag == GHConst.TAG_BODY_PART && sqrMagnitude >= hitBossVelocitySquare)
		{
			gameObject = ((!GameModel.IsRatedR()) ? explosionPSOnBossPrefab[base.weaponLevelInInt] : explosionPSRROnBossPrefab[base.weaponLevelInInt]);
			bool flag = true;
			if (dragScript != null && !dragScript.isBeingDragged)
			{
				flag = false;
			}
			SendBossMeleeDamage(iCollision, dragScript.isBeingDragged);
			hasCollidedBoss = true;
			StartCoroutine("RunHitCoolDownTimer");
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
		}
		else if (sqrMagnitude >= hitWallVelocitySquare && iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			gameObject = explosionPSOnWallPrefab[base.weaponLevelInInt];
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
		}
		if (iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			GHTool.PlaySound(collideWallSounds, base.transform.position);
		}
	}

	public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		base.WeaponAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
	}

	protected IEnumerator RunHitCoolDownTimer()
	{
		yield return new WaitForSeconds(hitCoolDownTime);
		hasCollidedBoss = false;
	}
}
