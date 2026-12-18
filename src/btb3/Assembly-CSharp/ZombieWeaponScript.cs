using System.Collections;
using UnityEngine;

public class ZombieWeaponScript : LWFWeaponScript
{
	public GameObject poopPrefab;

	protected float direction = 1f;

	protected float cooldown = 1f;

	protected float lifetime = 10f;

	protected float x_offset = 0.5f;

	protected float y_offset = 0.4f;

	protected bool makingPoop;

	protected override void Awake()
	{
		base.Awake();
		if (lwfScript == null)
		{
			Debug.LogError("lwfScript doesn't exist!");
			DestroyWeapon();
		}
	}

	protected override void Start()
	{
		SetColliderActive(isActive: true);
		SoundManager.instance.PlaySound(creationSounds, base.gameObject);
	}

	public override void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
	{
		base.InitWeaponScript(iWeaponPosition, iWeaponLevel);
		if (Random.value < 0.5f)
		{
			direction = -1f;
		}
		float orthographicSize = HUD.instance.hudCamera.orthographicSize;
		float num = orthographicSize * HUD.instance.hudCamera.aspect;
		Vector3 vector = new Vector3(direction * (num + x_offset), PlayScene.instance.getStageFloorY() + y_offset, theTransform.position.z);
		Vector3 iPosition = vector;
		iPosition.x *= -1f;
		theTransform.position = vector;
		Vector3 localScale = theTransform.localScale;
		localScale.x *= 0f - direction;
		theTransform.localScale = localScale;
		if (Random.value < 0.5f)
		{
			lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim0, loop: true);
		}
		else
		{
			lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim1, loop: true);
		}
		GHTool.MoveTo(base.gameObject, iPosition, lifetime);
		Invoke("DestroyWeapon", lifetime);
		playAttackSound();
	}

	protected override void OnCollisionEnter(Collision collider)
	{
		OnCollisionStay(collider);
		if (!makingPoop && poopPrefab != null && collider.gameObject.GetComponent<GunWeaponScript>() != null)
		{
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia12, 1);
			StartCoroutine(CreatePoops(1));
		}
	}

	protected void OnCollisionStay(Collision collider)
	{
		if (!alreadyHit && collider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			alreadyHit = true;
			SendBossDamage(collider);
			DoExplosion(GetExplosionPrefabOnBoss(), explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, collider.transform.position);
			SoundManager.instance.PlaySound(collideBossSounds, collider.transform.position);
			Invoke("resetAttack", cooldown);
		}
	}

	protected IEnumerator CreatePoops(int numToCreate)
	{
		makingPoop = true;
		for (int i = 0; i < numToCreate; i++)
		{
			PlayScene.instance.InstantiateManagedGO(poopPrefab, base.transform.position + Vector3.forward * 0.1f + Vector3.left * direction * -0.3f + Vector3.down * 0.22f, Quaternion.identity);
			yield return new WaitForSeconds(1f);
		}
		makingPoop = false;
	}

	protected void playAttackSound()
	{
		SoundManager.instance.PlaySound(creationSounds, theTransform.position);
		float time = Random.Range(2f, 6f);
		Invoke("playAttackSound", time);
	}

	protected void resetAttack()
	{
		alreadyHit = false;
	}
}
