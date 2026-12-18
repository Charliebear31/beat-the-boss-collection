using System.Collections;
using UnityEngine;

public class MedusaWeaponScript : SlashWeaponScript
{
	public GenericLWFScript lwfScript;

	public GameObject upgradeBeam;

	protected override void Start()
	{
		base.Start();
		if (base.weaponLevelInInt > 0 && upgradeBeam != null)
		{
			upgradeBeam.SetActive(value: true);
		}
	}

	protected override void Update()
	{
	}

	public override void DoSlash(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos)
	{
		Vector3 position = theTransform.position;
		Vector3 forward = iEndedPos - position;
		if (forward.x != 0f && forward.y != 0f)
		{
			Quaternion rotation = Quaternion.LookRotation(forward, Vector3.forward);
			rotation.x = 0f;
			rotation.y = 0f;
			base.gameObject.transform.rotation = rotation;
		}
	}

	protected override void OnTriggerEnter(Collider icollider)
	{
		if (!isSlashing || hasCollided)
		{
			return;
		}
		GameObject gameObject = icollider.gameObject;
		bool flag = true;
		BossScript boss = PlayScene.instance.GetBoss();
		if (boss != null)
		{
			flag = boss.IsBossDead();
		}
		if (!(gameObject.tag == "BodyPart") || flag)
		{
			return;
		}
		hasCollided = true;
		StartCoroutine(CoolDownExplosion());
		Vector3 velocity = icollider.GetComponent<Rigidbody>().velocity;
		if (velocity.y <= explosionForce)
		{
			velocity.y = explosionForce;
		}
		else
		{
			velocity.y += explosionForce;
		}
		if (!gameObject.GetComponent<Rigidbody>().isKinematic)
		{
			gameObject.GetComponent<Rigidbody>().velocity = velocity;
		}
		if (explosionPSOnBossPrefab[base.weaponLevelInInt] != null)
		{
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, icollider.transform.position);
		}
		if (!(gameObject.tag == "BodyPart"))
		{
			return;
		}
		SoundManager.instance.PlaySound(collideBossSounds, base.transform.position);
		SendBossDamage(gameObject.GetComponent<BodyPart>());
		if (gameObject.name == "body")
		{
			if (!gameObject.GetComponent<Rigidbody>().isKinematic)
			{
				gameObject.GetComponent<Rigidbody>().velocity = velocity * 2f;
			}
			return;
		}
		GameObject gameObject2 = PlayScene.instance.GetBoss().body.gameObject;
		if (!gameObject2.GetComponent<Rigidbody>().isKinematic)
		{
			gameObject2.GetComponent<Rigidbody>().velocity = velocity;
		}
	}

	protected virtual IEnumerator CoolDownExplosion()
	{
		yield return new WaitForSeconds(explosionCoolDown);
		hasCollided = false;
	}

	protected virtual void OnTriggerStay(Collider icollider)
	{
		if (icollider.gameObject.tag == "BodyPart" && !hasCollided)
		{
			OnTriggerEnter(icollider);
		}
	}

	public virtual void StartAnimation()
	{
		lwfScript.PlayAnimation();
	}

	public virtual void StopAnimation()
	{
		lwfScript.StopAnimation();
	}
}
