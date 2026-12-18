using UnityEngine;

public class BalloonScript : GrenadeWeaponScript
{
	private float stability = 0.3f;

	private float speed = 1f;

	private float outOfBounds = 1f;

	protected override void Start()
	{
		base.gameObject.GetComponent<tk2dSprite>().spriteId = base.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("Balloon0" + Random.Range(1, 6));
		outOfBounds = PlayScene.instance.GetCurrentStage().topWall.transform.position.y + 2f;
	}

	protected override void Update()
	{
		Vector3 lhs = Quaternion.AngleAxis(base.rigidbody.angularVelocity.magnitude * 57.29578f * stability / speed, base.rigidbody.angularVelocity) * base.transform.up;
		Vector3 vector = Vector3.Cross(lhs, Vector3.up);
		base.rigidbody.AddTorque(vector * speed * speed);
		if (Mathf.Abs(theTransform.position.y) > outOfBounds)
		{
			Object.Destroy(base.transform.parent.gameObject);
		}
	}

	public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (iTouchType == TouchType.OnBegan)
		{
			DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.transform.position);
		}
	}

	public override void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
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
				GHTool.PlaySound(explosionSounds, base.transform.position);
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
					if ((bool)collider.rigidbody)
					{
						collider.rigidbody.AddExplosionForce(iPower, iPosition, iRadius, iUpwardMult);
					}
					if (canDetonateOtherObject)
					{
						DetonateObject(collider.gameObject);
					}
				}
			}
		}
		if (Random.value < 0.1f)
		{
			PlayScene.instance.GetCurrentBoss().PlayWhackedAction();
		}
		Object.Destroy(base.transform.parent.gameObject);
	}

	protected override void OnDestroy()
	{
	}
}
