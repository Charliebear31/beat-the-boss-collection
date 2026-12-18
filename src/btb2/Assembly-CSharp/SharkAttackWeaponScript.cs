using System.Collections;
using UnityEngine;

public class SharkAttackWeaponScript : TeethToyWeaponScript
{
	protected bool sharkHasCollidedBoss;

	public float hitCoolDownTime = 0.5f;

	public float severeLimbChance = 0.7f;

	public bool activateTriggerStay;

	protected override void Start()
	{
		base.Start();
		Vector3 forward = PlayScene.instance.GetCurrentBoss().body.transform.position - base.transform.position;
		if (Random.value < 0.5f)
		{
			forward = PlayScene.instance.GetCurrentBoss().head.transform.position - base.transform.position;
		}
		if (PlayScene.instance.GetCurrentBoss().head.transform.position.x > base.transform.position.x && !directionflag)
		{
			Vector3 localScale = base.transform.localScale;
			localScale.x *= -1f;
			base.transform.localScale = localScale;
			directionflag = true;
		}
		else if (PlayScene.instance.GetCurrentBoss().head.transform.position.x < base.transform.position.x && directionflag)
		{
			Vector3 localScale2 = base.transform.localScale;
			localScale2.x *= -1f;
			base.transform.localScale = localScale2;
			directionflag = false;
		}
		Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		base.transform.rotation = rotation;
	}

	protected override void OnCollisionEnter(Collision collision)
	{
	}

	public virtual void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.gameObject.tag == "BodyPart" && !sharkHasCollidedBoss)
		{
			sharkHasCollidedBoss = true;
			StartCoroutine(RunHitCoolDownTimer());
			Jumptimestamp = Time.time;
			SendBossDamage(iCollider);
			if (iCollider.gameObject.name == "head" && GameModel.IsRatedR() && Random.value < severeLimbChance && !PlayScene.instance.GetBoss().IsBossDead() && !PlayScene.instance.GetBoss().isBossDrasticEffect)
			{
				StopCoroutine("SharkEatHead");
				StartCoroutine("SharkEatHead");
			}
			GHTool.PlaySound(collideBossSounds, base.transform.position);
			if (explosionPSOnBossPrefab != null)
			{
				Vector3 vector = (base.transform.position + iCollider.transform.position) / 2f;
				vector.z = -0.7f;
				DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.transform.position);
				GHTool.RotateBy(base.gameObject, new Vector3(0f, 0f, 180f), 4f);
			}
			keepLooking = false;
		}
		if (iCollider.gameObject.tag == "Bottom Wall")
		{
			MonoBehaviour.print("i'm on the ground!!!");
		}
	}

	private IEnumerator SharkEatHead()
	{
		PlayScene.instance.GetBoss().SeverBossHeadOffScreen(1.4f);
		PlayScene.instance.GetBoss().head.gameObject.GetComponent<Collider>().isTrigger = true;
		FixedJoint bite = base.gameObject.AddComponent<FixedJoint>();
		bite.connectedBody = PlayScene.instance.GetBoss().head.gameObject.rigidbody;
		yield return new WaitForSeconds(1f);
		bite.connectedBody = null;
		Vector3 iheadpos = PlayScene.instance.GetBoss().head.gameObject.transform.position;
		iheadpos.x = PlayScene.instance.GetBoss().body.gameObject.transform.position.x + 0.15f;
		iheadpos.y = PlayScene.instance.GetBoss().body.gameObject.transform.position.y - 0.15f;
		PlayScene.instance.GetBoss().head.gameObject.transform.position = iheadpos;
		PlayScene.instance.GetBoss().head.gameObject.rigidbody.AddForce(new Vector3(0f, 7500f, 0f));
		yield return new WaitForSeconds(0.3f);
		PlayScene.instance.GetBoss().head.gameObject.GetComponent<Collider>().isTrigger = false;
		Object.Destroy(base.gameObject);
	}

	public virtual void OnTriggerStay(Collider iCollider)
	{
		if (activateTriggerStay && iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !sharkHasCollidedBoss)
		{
			sharkHasCollidedBoss = true;
			SendBossDamage(iCollider);
			StartCoroutine(RunSharkHitCoolDownTimer());
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
			GHTool.RotateBy(base.gameObject, new Vector3(0f, 0f, 180f), 4f);
		}
	}

	protected IEnumerator RunSharkHitCoolDownTimer()
	{
		yield return new WaitForSeconds(hitCoolDownTime);
	}
}
