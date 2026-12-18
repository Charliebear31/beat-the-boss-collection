using System.Collections;
using UnityEngine;

public class FireballWeaponScript : WeaponScript
{
	public GameObject firePS;

	public float fireForce = 400f;

	public AudioClip fireSound;

	protected BossScript boss;

	protected GameObject PSeffect;

	protected Transform PSeffectT;

	protected float EnableColliderDur = 1f;

	protected override void Start()
	{
		base.Start();
		boss = PlayScene.instance.GetBoss();
		base.collider.enabled = false;
		StartCoroutine(EnableColliderSoon());
		if (firePS != null)
		{
			PSeffect = Object.Instantiate(firePS, base.transform.position, Quaternion.identity) as GameObject;
		}
		if (PSeffect != null)
		{
			PSeffectT = PSeffect.transform;
			PSeffectT.parent = base.transform;
		}
	}

	private IEnumerator EnableColliderSoon()
	{
		yield return new WaitForSeconds(EnableColliderDur);
		base.collider.enabled = true;
	}

	protected override void Update()
	{
		base.Update();
		if (PSeffectT != null)
		{
			PSeffectT.rotation = Quaternion.identity;
		}
	}

	public void fire()
	{
		if (fireSound != null)
		{
			GHTool.PlaySound(fireSound, base.transform.position);
		}
		if (boss == null)
		{
			boss = PlayScene.instance.GetCurrentBoss();
		}
		base.collider.enabled = true;
		base.gameObject.AddComponent<Rigidbody>();
		Vector3 vector = Vector3.zero;
		if (boss != null)
		{
			vector = boss.head.transform.position;
		}
		Vector3 vector2 = vector - base.transform.localPosition;
		base.rigidbody.AddForce(vector2 * fireForce, ForceMode.Acceleration);
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.name != base.gameObject.name)
		{
			base.OnCollisionEnter(iCollision);
			Object.Destroy(base.gameObject);
		}
	}
}
