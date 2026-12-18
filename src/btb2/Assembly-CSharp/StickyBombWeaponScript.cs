using System.Collections;
using UnityEngine;

public class StickyBombWeaponScript : GrenadeWeaponScript
{
	public const float BEEP_BEEP_SOUND_TIME = 0.5f;

	public AudioClip beepSound;

	public float chanceToSeverLimb = 0.01111f;

	protected bool hasBeepBeep;

	protected bool hasAttached;

	protected bool canAttach;

	protected override void Start()
	{
		base.Start();
		if (Random.value <= 0.5f)
		{
			canAttach = true;
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		StickyBombWeaponScript component = collision.gameObject.GetComponent<StickyBombWeaponScript>();
		if (hasAttached || !(component == null))
		{
			return;
		}
		if (collision.gameObject.tag == GHConst.TAG_BODY_PART && canAttach)
		{
			hasAttached = true;
			base.gameObject.transform.parent = collision.transform;
			GHTool.PlaySound(collideBossSounds, base.transform.position, 0.7f);
			if (Random.value > 0.8f)
			{
				PlayScene.instance.GetBoss().SetBossExpression(BossExpression.Surprised);
				StopCoroutine("MakeSad");
				StartCoroutine("MakeSad");
			}
			StartCoroutine(MakeWeaponLight());
			Object.Destroy(base.rigidbody);
		}
		else if (collision.gameObject.tag == GHConst.TAG_WALL)
		{
			GHTool.PlaySound(collideWallSounds, base.transform.position, 1f);
			canAttach = true;
		}
		else
		{
			GHTool.PlaySound(collideWallSounds, base.transform.position, 1f);
		}
	}

	protected IEnumerator MakeSad()
	{
		yield return new WaitForSeconds(1f);
		PlayScene.instance.GetBoss().SetBossExpression(BossExpression.Sad);
		StopCoroutine("MakeNormal");
		StartCoroutine("MakeNormal");
	}

	protected IEnumerator MakeNormal()
	{
		yield return new WaitForSeconds(2f);
		PlayScene.instance.GetBoss().SetBossExpression(BossExpression.Normal);
	}

	protected override IEnumerator WaitAndExplode(float seconds)
	{
		yield return new WaitForSeconds(seconds);
		GHTool.PlaySound(beepSound, base.gameObject.transform.position, 0.5f);
		hasBeepBeep = true;
		yield return new WaitForSeconds(0.25f);
		DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
		if (GameModel.IsRatedR() && hasAttached && Random.value < chanceToSeverLimb && base.transform.parent != null && base.transform.parent.gameObject.tag == GHConst.TAG_BODY_PART && base.transform.parent.gameObject != PlayScene.instance.GetCurrentBoss().head.gameObject)
		{
			PlayScene.instance.GetCurrentBoss().SeverBossLimb(base.transform.parent.gameObject);
		}
	}

	protected IEnumerator MakeWeaponLight()
	{
		yield return new WaitForSeconds(0.1f);
		Object.Destroy(base.gameObject.collider);
	}
}
