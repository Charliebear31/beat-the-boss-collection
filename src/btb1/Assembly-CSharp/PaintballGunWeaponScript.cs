using System;
using System.Collections;
using UnityEngine;

public class PaintballGunWeaponScript : WeaponScript
{
	public float[] COOL_DOWN_RAPID_CLICK = new float[3] { 0.2f, 0.1f, 0.05f };

	public float[] COOL_DOWN_HOLD = new float[3] { 0.9f, 0.6f, 0.4f };

	private float flyDuration = 0.2f;

	private Vector3 targetPosition;

	private GameObject splashObject;

	private bool bodyAttcked;

	public float launchSpeedX;

	public float launchSpeedY;

	protected override void Start()
	{
		base.Start();
		targetPosition = base.transform.position;
		Vector3 vector = targetPosition;
		float num = 0.2f;
		vector.x += Random.Range(0f - num, num);
		vector.y += Random.Range(0f - num, num);
		targetPosition = vector;
		float num2 = 180f;
		Vector3 zero = Vector3.zero;
		zero.z = Random.Range(0f - num2, num2);
		base.transform.eulerAngles = zero;
		float num3 = Random.Range(0.5f, 1f);
		base.transform.localScale = new Vector3(num3, num3, 1f);
		base.transform.position = new Vector3(20000f, 20000f, 20000f);
		StartCoroutine(FireIEnum());
	}

	public void AttackObject(GameObject attachToObject)
	{
		if (attachToObject == null)
		{
			return;
		}
		DestroyIfTooFarFromBossScript component = base.gameObject.GetComponent<DestroyIfTooFarFromBossScript>();
		if (attachToObject.tag == "BodyPart")
		{
			if (!bodyAttcked)
			{
				bodyAttcked = true;
				SendBossDamage(attachToObject.GetComponent<BodyPart>());
				targetPosition.z = attachToObject.transform.position.z - 0.01f;
				base.transform.position = targetPosition;
				ApplyRandomLaunchVelocity(attachToObject.rigidbody);
			}
			base.transform.parent = attachToObject.transform;
			component.CheckIfTooFar(attachToObject);
		}
		component.handler = (DestroyIfTooFarFromBossScript.DestroyIfTooFarHandler)Delegate.Combine(component.handler, new DestroyIfTooFarFromBossScript.DestroyIfTooFarHandler(DestroyIfTooFarAction));
	}

	protected void ApplyRandomLaunchVelocity(Rigidbody iRigidbody)
	{
		Vector3 velocity = iRigidbody.velocity;
		velocity.x = Random.Range(0f - launchSpeedX, launchSpeedX);
		velocity.y = Random.Range(0f, launchSpeedY);
		if (!iRigidbody.isKinematic)
		{
			iRigidbody.velocity = velocity;
		}
	}

	public void DestroyIfTooFarAction(string message)
	{
		MonoBehaviour.print("called in paintballgun ws");
		targetPosition.z = -0.01f;
		base.transform.position = targetPosition;
		base.transform.parent = null;
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
	}

	private IEnumerator FireIEnum()
	{
		GHUtility.PlaySound(creationSounds, targetPosition);
		GameObject testBall = UnityEngine.Object.Instantiate(Resources.Load("Prefabs/Weapon Prefabs/PaintBallPrefab") as GameObject) as GameObject;
		ZProjectileScript testBallScript = testBall.GetComponent<ZProjectileScript>();
		float randomXMax = 0.8f;
		float randomX = Random.Range(0f - randomXMax, randomXMax);
		testBallScript.PlayAnimation(new Vector2(targetPosition.x + randomX, -2.9f), new Vector2(targetPosition.x, targetPosition.y), 2.5f, 1f, flyDuration);
		tk2dSprite oneSprite = testBall.GetComponent<tk2dSprite>();
		int newID = oneSprite.GetSpriteIdByName("paintball" + (randomImageIndex + 2));
		if (newID > 0)
		{
			oneSprite.spriteId = newID;
		}
		yield return new WaitForSeconds(flyDuration);
		targetPosition.z = -0.01f;
		base.transform.position = targetPosition;
		Collider[] colliders = Physics.OverlapSphere(base.transform.position, explosionRadius);
		Collider[] array = colliders;
		foreach (Collider oneCollider in array)
		{
			if (oneCollider.rigidbody != null)
			{
				if (torqueToOthers > 0.1f)
				{
					oneCollider.rigidbody.AddTorque(0f, 0f, torqueToOthers);
				}
				if (explosionForce > 0.1f)
				{
					oneCollider.rigidbody.AddExplosionForce(explosionForce, base.transform.position, explosionRadius, explosionUpwardMult);
				}
			}
			AttackObject(splashObject);
		}
		GHUtility.PlaySound(collideBossSounds, base.transform.position);
	}

	public void SplashOnObject(GameObject iSplashObject)
	{
		splashObject = iSplashObject;
	}
}
