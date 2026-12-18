using System;
using System.Collections;
using UnityEngine;

public class CrowWeaponScript : WeaponScript
{
	public GameObject birdImage;

	public float flyMinDistance = 2f;

	public float flyMaxDistance = 3f;

	public float flySpeed = 2f;

	public float unitTimeToOrigin = 0.1f;

	public float minTime = 2f;

	public float maxTime = 4f;

	public AudioClip flySound;

	public float flySoundTime;

	public AudioClip attackSound;

	public int swoopSteps = 50;

	public float swoopTime = 1f;

	public int attackTotal = 5;

	private int attackCount;

	private float YPosition = 0.8f;

	private bool lookRight;

	private float flyDistance;

	private Transform boss;

	private Vector3 origin;

	private float startTime;

	private bool flapSound = true;

	private bool canHit = true;

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		lookRight = UnityEngine.Random.value > 0.5f;
		flyDistance = UnityEngine.Random.Range(flyMinDistance, flyMaxDistance);
		Vector3 position = base.gameObject.transform.position;
		position.y = YPosition + UnityEngine.Random.Range(-0.1f, 0.1f);
		base.gameObject.transform.position = position;
		origin = base.transform.position;
		Quaternion identity = Quaternion.identity;
		Vector3 eulerAngles = identity.eulerAngles;
		eulerAngles.z = 90f;
		identity.eulerAngles = eulerAngles;
		base.transform.rotation = identity;
		StartCoroutine("Fly");
		flapSound = true;
		StopCoroutine("FlapSound");
		StartCoroutine("FlapSound");
	}

	private IEnumerator Fly()
	{
		FlipImage(lookRight);
		float flyTime = UnityEngine.Random.Range(minTime, maxTime);
		float currentTime = 0f;
		if (lookRight)
		{
			GHTool.MoveBy(base.gameObject, Vector3.right * flyDistance / 2f, flySpeed / 2f);
		}
		else
		{
			GHTool.MoveBy(base.gameObject, Vector3.left * flyDistance / 2f, flySpeed / 2f);
		}
		yield return new WaitForSeconds(flySpeed / 2f);
		while (currentTime < flyTime)
		{
			currentTime += flySpeed;
			FlipImage(!lookRight);
			if (lookRight)
			{
				GHTool.MoveBy(base.gameObject, Vector3.right * flyDistance, flySpeed);
			}
			else
			{
				GHTool.MoveBy(base.gameObject, Vector3.left * flyDistance, flySpeed);
			}
			yield return new WaitForSeconds(flySpeed);
		}
		FlipImage(iRight: false);
		GetComponentInChildren<GHSpriteAnimationScript>().isAnimating = false;
		GHTool.ChangeSprite(GetComponentInChildren<tk2dSprite>(), "Crow3");
		StartCoroutine(Attack());
	}

	public IEnumerator FlapSound()
	{
		yield return new WaitForSeconds(flySoundTime);
	}

	public IEnumerator Attack()
	{
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss().headTransform;
		}
		Vector3 birdOrigin = base.transform.position;
		Vector3 headPos = boss.position;
		Vector3 birdFinal = birdOrigin;
		if (birdOrigin.x > headPos.x)
		{
			birdFinal.x = headPos.x - (birdOrigin.x - headPos.x);
		}
		else
		{
			birdFinal.x = headPos.x + (headPos.x - birdOrigin.x);
		}
		flapSound = false;
		GHTool.PlaySound(attackSound);
		for (int i = 0; i < swoopSteps; i++)
		{
			Vector3 newPos = base.transform.position;
			float birdXDistance = Mathf.Abs(birdOrigin.x - birdFinal.x);
			if (birdOrigin.x > headPos.x)
			{
				newPos.x -= birdXDistance / (float)swoopSteps;
			}
			else
			{
				newPos.x += birdXDistance / (float)swoopSteps;
			}
			newPos.y = birdOrigin.y - (birdOrigin.y - headPos.y) * Mathf.Sin((float)Math.PI / 180f * (180f / (float)swoopSteps * (float)i));
			base.transform.position = newPos;
			if (i < swoopSteps / 2 - 2 || i > swoopSteps / 2 + 2)
			{
				Vector3 aimPosition = headPos - base.transform.position;
				if (i > swoopSteps / 2)
				{
					aimPosition *= -1f;
				}
				Quaternion rotation = Quaternion.LookRotation(aimPosition, new Vector3(0f, 0f, -1f));
				rotation.x = 0f;
				rotation.y = 0f;
				base.transform.rotation = rotation;
			}
			yield return new WaitForSeconds(swoopTime / (float)swoopSteps);
		}
		GetComponentInChildren<GHSpriteAnimationScript>().isAnimating = true;
		Quaternion newRot = Quaternion.identity;
		Vector3 newEuler = newRot.eulerAngles;
		newEuler.z = 90f;
		newRot.eulerAngles = newEuler;
		base.transform.rotation = newRot;
		Vector3 distanceToOrigin = origin - base.transform.position;
		FlipImage(distanceToOrigin.x > 0f);
		GHTool.MoveBy(base.gameObject, distanceToOrigin, unitTimeToOrigin * distanceToOrigin.x);
		yield return new WaitForSeconds(unitTimeToOrigin * distanceToOrigin.x);
		Start();
	}

	public void FlipImage(bool iRight)
	{
		Vector3 localScale = birdImage.transform.localScale;
		if (iRight)
		{
			if (localScale.x > 0f)
			{
				localScale.x *= -1f;
			}
		}
		else if (localScale.x < 0f)
		{
			localScale.x *= -1f;
		}
		GHTool.ScaleTo(birdImage, localScale, 0.25f);
		lookRight = iRight;
	}

	public void OnTriggerEnter(Collider iCollider)
	{
		if (!(iCollider.tag == GHConst.TAG_BODY_PART) || !canHit)
		{
			return;
		}
		canHit = false;
		StartCoroutine(CanHitSoon());
		SendBossDamage(iCollider);
		AddForceAndTorque(explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.transform.position);
		attackCount++;
		if (attackCount >= attackTotal)
		{
			if (destroyPSPrefab != null)
			{
				GameObject gameObject = UnityEngine.Object.Instantiate(destroyPSPrefab, base.transform.position, Quaternion.identity) as GameObject;
			}
			if (collideBossSounds[0] != null)
			{
				GHTool.PlaySound(collideBossSounds[0]);
			}
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	public IEnumerator CanHitSoon()
	{
		yield return new WaitForSeconds(1f);
		canHit = true;
	}
}
