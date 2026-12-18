using System.Collections;
using UnityEngine;

public class SpikedBatWeaponScript : MeleeWeaponScript
{
	protected bool attached;

	protected float breakForce = 45f;

	public AudioClip hitSound;

	public GameObject NailedBatTooth;

	private bool willSpurtChunk;

	private BossScript BS;

	protected override void Start()
	{
		base.Start();
		BS = PlayScene.instance.GetBoss();
		if (Random.Range(1, 100) % 2 == 1)
		{
			base.gameObject.transform.localScale = new Vector3(1f, -1f, 1f);
		}
		base.transform.position = new Vector3(base.transform.position.x, base.transform.position.y, -0.49f);
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		if (!(base.gameObject.GetComponent<Rigidbody>().velocity.sqrMagnitude >= hitBossVelocitySquare))
		{
			return;
		}
		bool flag = false;
		ContactPoint[] contacts = iCollision.contacts;
		foreach (ContactPoint contactPoint in contacts)
		{
			if (contactPoint.thisCollider.name == "spike")
			{
				flag = true;
			}
		}
		float sqrMagnitude = GetComponent<Rigidbody>().velocity.sqrMagnitude;
		if (!flag && !attached && iCollision.gameObject.tag == GHConst.TAG_BODY_PART && sqrMagnitude > 7f)
		{
			BossScript boss = PlayScene.instance.GetBoss();
			if (iCollision.gameObject.name == "head" && GameModel.IsRatedR() && Random.value > 0.3f && base.weaponLevelInInt == 1 && NailedBatTooth != null)
			{
				StartCoroutine(spurtBrain(GetComponent<Rigidbody>().position, GetComponent<Rigidbody>().velocity, 0.15f));
			}
		}
		if (!flag || attached || !(iCollision.gameObject.tag == GHConst.TAG_BODY_PART) || !(sqrMagnitude < 14f) || !(sqrMagnitude > 0.1f))
		{
			return;
		}
		BossScript boss2 = PlayScene.instance.GetBoss();
		if (!(boss2 != null) || (!(iCollision.gameObject == boss2.head.gameObject) && !(iCollision.gameObject == boss2.body.gameObject)))
		{
			return;
		}
		if (GetExplosionPrefabOnBoss() != null)
		{
			PlayScene.instance.InstantiateManagedGO(GetExplosionPrefabOnBoss(), base.transform.position, base.transform.rotation);
		}
		if (hitSound != null)
		{
			SoundManager.instance.PlaySound(hitSound, base.transform.position);
		}
		if (!attached && sqrMagnitude > 1f)
		{
			HingeJoint hingeJoint = base.gameObject.AddComponent<HingeJoint>();
			hingeJoint.connectedBody = iCollision.gameObject.GetComponent<Rigidbody>();
			hingeJoint.breakForce = breakForce;
			StartCoroutine(CanAttachAgainSoon());
			if (iCollision.gameObject.name == "head" && Random.value > 0.7f && GameModel.IsRatedR())
			{
				BS.SeverBossLimb(BodyPartType.Head);
				StartCoroutine(DropHead(hingeJoint));
				hingeJoint.breakForce = 10000f;
			}
		}
	}

	private IEnumerator spurtBrain(Vector3 position, Vector3 velocity, float delay)
	{
		yield return new WaitForSeconds(delay);
		float tempRand = Random.value;
		if ((double)tempRand < 0.5)
		{
			GHTool.SwitchImageTo(NailedBatTooth, "NewTooth1");
		}
		else
		{
			GHTool.SwitchImageTo(NailedBatTooth, "NewTooth2");
		}
		GameObject brainGO = PlayScene.instance.InstantiateManagedGO(NailedBatTooth, position, Quaternion.identity);
		if (brainGO != null)
		{
			brainGO.GetComponent<Rigidbody>().AddForce(velocity * 0.8f, ForceMode.VelocityChange);
		}
		brainGO.GetComponent<Rigidbody>().AddTorque(Vector3.forward * 3000f);
	}

	private IEnumerator DropHead(HingeJoint joint)
	{
		yield return new WaitForSeconds(3f);
		joint.breakForce = 0f;
		if (BS != null)
		{
			BS.AttachBossLimbs();
		}
	}

	private IEnumerator CanAttachAgainSoon()
	{
		yield return new WaitForSeconds(0.5f);
		attached = false;
	}
}
