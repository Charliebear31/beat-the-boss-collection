using UnityEngine;

public class MolotovFireScript : MonoBehaviour
{
	public float minFireTime = 2f;

	public float maxFireTime = 5f;

	public float stickChance = 0.2f;

	public float damage = 0.5f;

	public float damageCooldown = 0.5f;

	public float coin = 0.1f;

	public WeaponID weaponID = WeaponID.Molotov;

	public WoundID woundID = WoundID.Burn;

	protected bool inCooldown;

	private bool stuck;

	protected virtual void Start()
	{
		Object.Destroy(base.gameObject, Random.Range(minFireTime, maxFireTime));
	}

	public virtual void Init(float minTime, float maxTime, WeaponID weapon)
	{
		minFireTime = minTime;
		maxFireTime = maxTime;
		weaponID = weapon;
	}

	protected virtual void OnCollisionEnter(Collision iCollision)
	{
		if (!stuck && Random.value < stickChance)
		{
			Vector3 point = iCollision.contacts[0].point;
			point.z = -0.54f;
			stuck = true;
			base.transform.position = point;
			BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
			if (currentBoss != null)
			{
				currentBoss.AttachToBoss(base.gameObject, iCollision.gameObject);
			}
		}
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && !inCooldown)
		{
			DamageBoss(iCollision.gameObject.GetComponent<BodyPart>());
		}
	}

	protected virtual void OnCollisionStay(Collision iCollision)
	{
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && !inCooldown)
		{
			DamageBoss(iCollision.gameObject.GetComponent<BodyPart>());
		}
	}

	private void DamageBoss(BodyPart bodyPart)
	{
		if (bodyPart != null)
		{
			bodyPart.bossScript.AttackBoss(damage, coin, woundID, weaponID, bodyPart, iCanSetExpression: true);
			inCooldown = true;
			Invoke("Cooldown", damageCooldown);
		}
	}

	private void Cooldown()
	{
		inCooldown = false;
	}

	private void OnDestroy()
	{
		MolotovWeaponScript.FireDestroyed();
	}
}
