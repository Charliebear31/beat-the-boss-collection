using System.Collections;
using UnityEngine;

public class PianoWeaponScript : WeaponScript
{
	private double updateTime = 0.2;

	private double timestamp;

	public GameObject FloorImpactPS;

	public float hitBossVelocitySquare;

	public bool hasHitFloor;

	public GameObject DamageBox;

	public AudioClip pianoCrashSound;

	private bool isPiano = true;

	protected override void Start()
	{
		StartCoroutine("AutoDestoryGameObject");
		DamageBox.GetComponent<PianoPassthroughDamageScript>().SetWeaponLevel(base.weaponLevelInInt);
		float value = Random.value;
		if (value > 0.5f)
		{
			GHTool.ChangeSprite(GetComponent<tk2dSprite>(), "Piano2");
			isPiano = false;
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		float sqrMagnitude = base.gameObject.rigidbody.velocity.sqrMagnitude;
		GameObject iExplosionPrefab = null;
		if (iCollision.gameObject.tag == GHConst.TAG_WALL && iCollision.gameObject.name == "BottomWall" && !hasHitFloor)
		{
			GHTool.PlaySound(collideWallSounds[0]);
			if (isPiano && (bool)pianoCrashSound)
			{
				GHTool.PlaySound(pianoCrashSound);
			}
			BossScript boss = PlayScene.instance.GetBoss();
			DoExplosion(iExplosionPrefab, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, boss.gameObject.transform.position);
			Vector3 position = base.transform.position;
			position.y -= 0.3f;
			DoExplosion(FloorImpactPS, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, position);
			hasHitFloor = true;
			PlayScene.instance.mainCameraScript.shakeCamera(0.1f, 0.01f);
		}
	}

	public override void DestroyWeapon()
	{
		StartCoroutine(SelfDestruct());
	}

	private IEnumerator SelfDestruct()
	{
		PlayScene.instance.GetBoss().SetBossExpression(BossExpression.Normal);
		Vector3 exitForce = new Vector3(1 - 2 * Random.Range(0, 2), 2f, 0f);
		if (PlayScene.instance.GetCurrentStageID() == StageID.Spaceship)
		{
			exitForce = new Vector3(0f, -2f, 0f);
		}
		if (base.rigidbody != null)
		{
			base.rigidbody.AddForce(exitForce, ForceMode.VelocityChange);
		}
		GetComponent<Collider>().isTrigger = true;
		yield return new WaitForSeconds(1.5f);
		Object.Destroy(base.gameObject);
	}
}
