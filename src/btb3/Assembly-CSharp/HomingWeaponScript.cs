using UnityEngine;

public class HomingWeaponScript : WeaponScript
{
	public bool destroyAfterCollision;

	public bool homingEnabled;

	public float homingForce = 100f;

	public float homingMaximumSpeed = 2f;

	public float homingRotateSpeed = 500f;

	protected BossScript boss;

	protected override void Start()
	{
		base.Start();
		boss = PlayScene.instance.GetBoss();
	}

	protected virtual void FixedUpdate()
	{
		if (boss == null)
		{
			PlayScene.instance.GetBoss();
		}
		if (!(boss == null) && homingEnabled && base.gameObject.GetComponent<Rigidbody>() != null)
		{
			float num = homingForce * Time.deltaTime;
			base.gameObject.GetComponent<Rigidbody>().AddForce((boss.body.transform.position - base.gameObject.transform.position).normalized * num, ForceMode.Acceleration);
			if (base.gameObject.GetComponent<Rigidbody>().velocity != Vector3.zero)
			{
				Quaternion b = Quaternion.LookRotation(base.gameObject.GetComponent<Rigidbody>().velocity, new Vector3(0f, 0f, -1f));
				b.x = 0f;
				b.y = 0f;
				base.gameObject.transform.rotation = Quaternion.Slerp(base.gameObject.transform.rotation, b, Time.deltaTime * homingRotateSpeed);
			}
			if (base.gameObject.GetComponent<Rigidbody>().velocity.magnitude > homingMaximumSpeed)
			{
				base.gameObject.GetComponent<Rigidbody>().velocity = base.gameObject.GetComponent<Rigidbody>().velocity.normalized * homingMaximumSpeed;
			}
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		if (destroyAfterCollision)
		{
			DestroyWeapon();
		}
	}
}
