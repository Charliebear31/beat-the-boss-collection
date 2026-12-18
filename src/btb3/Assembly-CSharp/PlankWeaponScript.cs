using System.Collections;
using UnityEngine;

public class PlankWeaponScript : MeleeWeaponScript
{
	protected bool attached;

	protected float breakForce = 50f;

	public AudioClip hitSound;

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
		if (!flag || attached || !(iCollision.gameObject.tag == GHConst.TAG_BODY_PART) || !(sqrMagnitude < 8f))
		{
			return;
		}
		BossScript boss = PlayScene.instance.GetBoss();
		if (!(boss != null) || (!(iCollision.gameObject == boss.head.gameObject) && !(iCollision.gameObject == boss.body.gameObject)))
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
		if (!attached)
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
