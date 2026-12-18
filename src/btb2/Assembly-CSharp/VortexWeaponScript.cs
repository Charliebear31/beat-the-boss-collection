using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VortexWeaponScript : WeaponScript
{
	public new GameObject particleEmitter;

	private ParticleSystem ps;

	private GameObject explosionPrefab;

	public float psSpinSpeed = 0.01f;

	public float vortexTimeAlive = 2f;

	public float vortexForce = 200f;

	private List<Rigidbody> colliders;

	private new SphereCollider collider;

	protected override void Start()
	{
		base.Start();
		if (particleEmitter != null)
		{
			ps = particleEmitter.GetComponent<ParticleSystem>();
		}
		colliders = new List<Rigidbody>();
		this.collider = GetComponent<SphereCollider>();
		Collider[] array = Physics.OverlapSphere(base.gameObject.transform.position, this.collider.radius);
		foreach (Collider collider in array)
		{
			if (collider.gameObject.rigidbody != null)
			{
				colliders.Add(collider.gameObject.rigidbody);
			}
		}
		explosionPrefab = GetExplosionPrefabOnBoss();
		StartCoroutine(LookForNewColliders());
		StartCoroutine(WaitAndExplode());
	}

	protected override void Update()
	{
		for (int num = colliders.Count - 1; num >= 0; num--)
		{
			Rigidbody rigidbody = colliders[num];
			if (rigidbody != null)
			{
				Vector3 vector = base.transform.position - rigidbody.gameObject.transform.position;
				vector.Normalize();
				rigidbody.AddForce(vector * vortexForce * rigidbody.gameObject.rigidbody.mass);
				rigidbody.AddTorque(0f, 0f, 10f);
			}
			else
			{
				colliders.RemoveAt(num);
			}
		}
	}

	public override void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
	{
		base.InitWeaponScript(iWeaponPosition, iWeaponLevel);
		Vector3 position = PlayScene.instance.mainCamera.transform.position;
		GHTool.MoveTo(base.gameObject, new Vector3((!(base.gameObject.transform.position.x - position.x >= 0f)) ? (position.x - 1f) : (position.x + 1f), 0.1f, 1f), 1f);
	}

	private IEnumerator WaitAndExplode()
	{
		yield return new WaitForSeconds(vortexTimeAlive);
		if (explosionPrefab != null)
		{
			DoExplosion(explosionPrefab, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.gameObject.transform.position);
		}
		DestroyWeapon();
	}

	private IEnumerator LookForNewColliders()
	{
		while (true)
		{
			yield return new WaitForSeconds(0.2f);
			Collider[] collidersArr = Physics.OverlapSphere(base.gameObject.transform.position, collider.radius);
			foreach (Collider c in collidersArr)
			{
				if (c.gameObject.rigidbody != null && colliders.IndexOf(c.gameObject.rigidbody) < 0)
				{
					colliders.Add(c.gameObject.rigidbody);
				}
			}
		}
	}
}
