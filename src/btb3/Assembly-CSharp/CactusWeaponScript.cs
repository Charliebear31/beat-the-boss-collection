using System.Collections;
using UnityEngine;

public class CactusWeaponScript : WeaponScript
{
	public GameObject cactusArmLeft;

	public GameObject cactusArmRight;

	public GameObject cactusHead;

	public Transform leftArmAnchor;

	public Transform rightArmAnchor;

	public Transform headAnchor;

	public AudioClip destroySound;

	public AudioClip cactusRightSound;

	public AudioClip cactusLeftSound;

	public AudioClip mexicanMusic;

	public float cooldownAfterHit = 0.5f;

	public float resetMusicTime = 7f;

	public float swingAngle = 15f;

	public float swingTime = 0.4f;

	protected float swingTimer;

	protected bool swingingRight;

	protected bool hitCooldown;

	protected static int cactusCount;

	public AudioSource cactusMusic;

	protected static int cactusCreationCount;

	protected override void Start()
	{
		base.Start();
		base.transform.rotation = Quaternion.identity;
		hitCooldown = false;
		cactusCount++;
		cactusCreationCount = (cactusCreationCount + 1) % 10;
		Vector3 position = theTransform.position;
		float num = -0.48f;
		num = position.z - 0.0001f * (float)cactusCreationCount;
		position.z = num;
		base.gameObject.transform.position = position;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (!hitCooldown)
		{
			base.OnCollisionEnter(iCollision);
			StartCoroutine(HitCooldown());
		}
	}

	protected override void Update()
	{
		base.Update();
		if (swingingRight)
		{
			swingTimer += Time.deltaTime;
			if (swingTimer >= swingTime)
			{
				swingingRight = false;
				swingTimer = swingTime;
				SoundManager.instance.PlaySound(cactusLeftSound, base.transform.position);
			}
		}
		else
		{
			swingTimer -= Time.deltaTime;
			if (swingTimer <= 0f - swingTime)
			{
				swingingRight = true;
				swingTimer = 0f - swingTime;
				SoundManager.instance.PlaySound(cactusRightSound, base.transform.position);
			}
		}
		float num = swingTimer / swingTime * swingAngle;
		if (cactusHead != null && headAnchor != null)
		{
			cactusHead.transform.RotateAround(headAnchor.position, Vector3.forward, num - cactusHead.transform.rotation.eulerAngles.z);
		}
		if (cactusArmLeft != null && leftArmAnchor != null)
		{
			cactusArmLeft.transform.RotateAround(leftArmAnchor.position, Vector3.forward, 0f - num - cactusArmLeft.transform.rotation.eulerAngles.z);
		}
		if (cactusArmRight != null && rightArmAnchor != null)
		{
			cactusArmRight.transform.RotateAround(rightArmAnchor.position, Vector3.forward, 0f - num - cactusArmRight.transform.rotation.eulerAngles.z);
		}
	}

	protected virtual IEnumerator RestartMusic()
	{
		yield return new WaitForSeconds(resetMusicTime);
		SoundManager.instance.PlaySound(mexicanMusic, base.transform.position);
	}

	private IEnumerator HitCooldown()
	{
		hitCooldown = true;
		yield return new WaitForSeconds(cooldownAfterHit);
		hitCooldown = false;
	}

	public virtual void PublicDoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		DoExplosion(iExplosionPrefab, iForce, iTorque, iRadius, iUpwardMult, iPosition);
	}

	protected override void OnDestroy()
	{
		if (--cactusCount == 0 && cactusMusic != null)
		{
			Object.Destroy(cactusMusic);
		}
		base.OnDestroy();
	}
}
