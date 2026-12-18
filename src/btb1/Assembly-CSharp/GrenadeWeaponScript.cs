using System.Collections;
using UnityEngine;

public class GrenadeWeaponScript : WeaponScript
{
	public float[] COOL_DOWN_RAPID_CLICK = new float[3] { 1.4f, 1.35f, 1.3f };

	public float explosionTime = -1f;

	private float DRAG_WAIT_TIME = 0.8f;

	protected float explosionTimer;

	protected override void Reset()
	{
		base.Reset();
	}

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		GHDraggableObject component = base.gameObject.GetComponent<GHDraggableObject>();
		if (component != null)
		{
			component.isDraggable = false;
			StartCoroutine(WaitAndEnableDragging(DRAG_WAIT_TIME, component));
		}
	}

	protected override void Update()
	{
		base.Update();
		explosionTimer += Time.deltaTime;
		if (explosionTimer > explosionTime)
		{
			DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
			explosionTimer = 0f;
		}
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
		base.InitialLaunch(aimPosition, force);
		GHUtility.PlaySound(creationSounds, base.transform.position);
	}

	private IEnumerator WaitAndEnableDragging(float seconds, GHDraggableObject dragScript)
	{
		yield return new WaitForSeconds(seconds);
		dragScript.isDraggable = true;
	}

	public virtual void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		Vector3 iPosition2 = iPosition;
		if (destroyAnimationInFrontOfBoss)
		{
			iPosition2.z = -0.54f;
		}
		GameObject currentExplosionPrefab = GetCurrentExplosionPrefab();
		if (currentExplosionPrefab != null)
		{
			GameController.instance.InstantiatePS(currentExplosionPrefab, iPosition2, Quaternion.identity);
			if (explosionSounds.Length > 0)
			{
				GHUtility.PlaySound(explosionSounds, base.transform.position);
			}
			if (explosionForce > 1f)
			{
				Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
				Collider[] array2 = array;
				foreach (Collider collider in array2)
				{
					if ((bool)collider)
					{
						BodyPart component = collider.gameObject.GetComponent<BodyPart>();
						if ((bool)component && component.bodyPartType == BodyPartType.Body)
						{
							SendBossDamage(component);
						}
						if ((bool)collider.rigidbody)
						{
							collider.rigidbody.AddExplosionForce(iPower, iPosition, iRadius, iUpwardMult);
						}
						DetonateObject(collider.gameObject);
					}
				}
			}
		}
		DestroyWeapon();
	}

	protected override void OnCollisionEnter(Collision collision)
	{
	}
}
