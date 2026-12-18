using UnityEngine;

public class LWFWeaponScript : WeaponScript
{
	public WeaponLWFScript lwfScript;

	protected Collider thisCollider;

	protected bool alreadyHit;

	protected override void Awake()
	{
		base.Awake();
		thisCollider = GetComponent<Collider>();
		alreadyHit = false;
		if (lwfScript != null)
		{
			lwfScript.RegisterWeaponActiveDelegate(WeaponActiveHandler);
			lwfScript.RegisterAnimationCompleteDelegate(AnimationCompleteHandler);
		}
	}

	protected override void Start()
	{
		SetColliderActive(isActive: false);
	}

	protected virtual void OnTriggerEnter(Collider collider)
	{
		if (!alreadyHit && collider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			alreadyHit = true;
			SendBossDamage(collider);
			DoExplosion(GetExplosionPrefabOnBoss(), explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, collider.transform.position);
			SoundManager.instance.PlaySound(collideBossSounds, collider.transform.position);
		}
	}

	protected virtual void WeaponActiveHandler(bool isActive)
	{
		SetColliderActive(isActive);
		if (!isActive)
		{
			alreadyHit = false;
		}
	}

	protected virtual void AnimationCompleteHandler(int startFrame, int endFrame)
	{
	}

	protected virtual void SetColliderActive(bool isActive)
	{
		if (thisCollider != null)
		{
			thisCollider.enabled = isActive;
		}
	}

	public override void InitializeCustomization(SkinID skinID)
	{
		bool flag = false;
		if (!lwfScript.gameObject.activeInHierarchy)
		{
			lwfScript.gameObject.SetActive(value: true);
			flag = true;
		}
		base.InitializeCustomization(skinID);
		if (flag)
		{
			lwfScript.gameObject.SetActive(value: false);
		}
	}
}
