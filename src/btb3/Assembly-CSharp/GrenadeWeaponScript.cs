using System.Collections;
using UnityEngine;

public class GrenadeWeaponScript : WeaponScript
{
	public float explosionTime = -1f;

	public GameObject[] explosionPrefab = new GameObject[2];

	public float[] chanceToSeverLimbsOnHit = new float[2];

	protected float DRAG_WAIT_TIME = 0.8f;

	protected float explosionTimer;

	protected override void Start()
	{
		base.Start();
		DraggableObject component = base.gameObject.GetComponent<DraggableObject>();
		if (component != null)
		{
			component.isDraggable = false;
			StartCoroutine(WaitAndEnableDragging(DRAG_WAIT_TIME, component));
		}
		if (explosionTime > 0f)
		{
			StartCoroutine(WaitAndExplode(explosionTime));
		}
	}

	protected IEnumerator WaitAndEnableDragging(float seconds, DraggableObject dragScript)
	{
		yield return new WaitForSeconds(seconds);
		dragScript.isDraggable = true;
	}

	protected virtual IEnumerator WaitAndExplode(float seconds)
	{
		yield return new WaitForSeconds(seconds);
		DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
	}

	public override void DoExplosion(Vector3 iPosition)
	{
		DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
	}

	public virtual void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		Vector3 position = iPosition;
		if (explosionPSInFrontOfBoss)
		{
			position.z = -0.54f;
		}
		if (explosionPrefab[base.weaponLevelInInt] != null)
		{
			Object.Instantiate(explosionPrefab[base.weaponLevelInInt], position, Quaternion.identity);
			if (explosionSounds.Length > 0)
			{
				SoundManager.instance.PlaySound(explosionSounds, base.transform.position);
			}
			if (explosionForce > 1f)
			{
				Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
				Collider[] array2 = array;
				foreach (Collider collider in array2)
				{
					if (!collider)
					{
						continue;
					}
					BodyPart component = collider.gameObject.GetComponent<BodyPart>();
					if (component != null)
					{
						if (component.bodyPartType == BodyPartType.Head)
						{
							SendBossDamage(component);
						}
						else if (GameModel.IsRatedR() && Random.value < chanceToSeverLimbsOnHit[base.weaponLevelInInt])
						{
							PlayScene.instance.GetBoss().SeverBossLimb(component.gameObject);
						}
					}
					if ((bool)collider.GetComponent<Rigidbody>())
					{
						collider.GetComponent<Rigidbody>().AddExplosionForce(iPower, iPosition, iRadius, iUpwardMult);
					}
					if (canDetonateOtherObject)
					{
						DetonateObject(collider.gameObject);
					}
				}
			}
		}
		DestroyWeapon();
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			SoundManager.instance.PlaySound(collideBossSounds, iCollision.transform.position);
		}
		else if (iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			SoundManager.instance.PlaySound(collideWallSounds, iCollision.transform.position);
		}
	}
}
