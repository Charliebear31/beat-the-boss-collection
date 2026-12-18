using System.Collections;
using UnityEngine;

public class CrossbowSawWeaponScript : WeaponScript
{
	public float minVel = 5f;

	public AudioClip bounceSound;

	public int totalBounces = 10;

	public bool beingHeld = true;

	public GameObject bouncePS;

	public float hitCoolDownTime = 1f;

	public float bossHitForce = 100f;

	protected int bounces;

	protected Vector3 oldPos;

	protected Rigidbody thePhysics;

	public float[] drillChance = new float[2] { 0.1f, 0.25f };

	public float[] drillChanceRR = new float[2] { 0.1f, 0.25f };

	public int drillCount = 2;

	public float bossHeadRadius = 0.32f;

	public GameObject[] drillPSPrefab;

	public GameObject[] drillPSPrefabRR;

	public AudioClip[] drillSound;

	public float drillTime = 0.5f;

	public float timeBetweenDrills = 0.5f;

	protected bool drilling;

	protected override void Start()
	{
		base.Start();
		thePhysics = GetComponent<Rigidbody>();
		if (GameModel.IsRatedR())
		{
			drillChance = drillChanceRR;
			drillPSPrefab = drillPSPrefabRR;
		}
	}

	protected override void Update()
	{
		base.Update();
		if (!drilling)
		{
			thePhysics.rotation = Quaternion.FromToRotation(new Vector3(0f, 1f, 0f), new Vector3(thePhysics.velocity.x, thePhysics.velocity.y, 0f));
			if (thePhysics.velocity.magnitude < minVel)
			{
				Vector3 velocity = thePhysics.velocity;
				velocity.Normalize();
				velocity *= minVel;
				thePhysics.velocity = velocity;
			}
			oldPos = theTransform.position;
		}
	}

	public void OnTriggerEnter(Collider iCollider)
	{
		GameObject gameObject = null;
		PlayScene.instance.InstantiateManagedGO(bouncePS, theTransform.position, Quaternion.identity);
		if (iCollider.gameObject.name == "head" && Random.value < drillChance[base.weaponLevelInInt] && bounces >= 5)
		{
			Transform transform = iCollider.gameObject.transform;
			Vector3 position = transform.position + (theTransform.position - transform.position).normalized * bossHeadRadius;
			position.z = -0.48f;
			theTransform.position = position;
			theTransform.parent = iCollider.gameObject.transform;
			drilling = true;
			ResetDestroyTimer(7f);
			Object.Destroy(GetComponent<Rigidbody>());
			SphereCollider component = base.gameObject.GetComponent<SphereCollider>();
			if (component != null)
			{
				Object.Destroy(component);
			}
			StartCoroutine(Drill(iCollider));
		}
		else if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollided)
		{
			gameObject = GetExplosionPrefabOnBoss();
			SoundManager.instance.PlaySound(collideBossSounds, iCollider.transform.position);
			SendBossDamage(iCollider);
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			hasCollided = true;
			StartCoroutine(HitCoolDown());
			Vector3 velocity = GetComponent<Rigidbody>().velocity;
			iCollider.gameObject.GetComponent<Rigidbody>().AddForce(velocity.normalized * bossHitForce, ForceMode.Impulse);
			velocity.x *= -1f;
			velocity.y *= -1f;
			base.gameObject.GetComponent<Rigidbody>().velocity = velocity;
			bounces++;
		}
		else
		{
			if (!(iCollider.gameObject.tag == GHConst.TAG_WALL))
			{
				return;
			}
			if (bounces >= totalBounces)
			{
				gameObject = GetExplosionPrefabOnWall();
				DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
				DestroyWeapon();
			}
			else
			{
				Vector3 velocity2 = GetComponent<Rigidbody>().velocity;
				if (iCollider.GetComponent<Collider>().name == "LeftWall" || iCollider.GetComponent<Collider>().name == "RightWall")
				{
					velocity2.x *= -1f;
				}
				else if (iCollider.GetComponent<Collider>().name == "Ceiling" || iCollider.GetComponent<Collider>().name == "Floor")
				{
					velocity2.y *= -1f;
				}
				base.gameObject.GetComponent<Rigidbody>().velocity = velocity2;
				SoundManager.instance.PlaySound(collideWallSounds, theTransform.position, 0.55f);
			}
			bounces++;
		}
	}

	protected virtual IEnumerator HitCoolDown()
	{
		yield return new WaitForSeconds(hitCoolDownTime);
		hasCollided = false;
	}

	protected virtual IEnumerator Drill(Collider iCollider)
	{
		Transform bossHeadT = iCollider.gameObject.transform;
		PlayScene.instance.InstantiateManagedGO(drillPSPrefab[base.weaponLevelInInt], theTransform.position, bossHeadT.rotation);
		float drillAmount = (bossHeadRadius - 0.1f) * 0.5f;
		float localPosMag = theTransform.localPosition.magnitude;
		Vector3 newLocalPos = theTransform.localPosition.normalized * (localPosMag - drillAmount);
		newLocalPos.z = theTransform.localPosition.z;
		GHTool.MoveTo(base.gameObject, newLocalPos, drillTime * (float)drillCount);
		if (drillSound != null)
		{
			SoundManager.instance.PlaySound(drillSound, theTransform.position);
		}
		yield return new WaitForSeconds(drillTime);
		for (int i = 0; i < drillCount; i++)
		{
			PlayScene.instance.InstantiateManagedGO(drillPSPrefab[base.weaponLevelInInt], theTransform.position, bossHeadT.rotation);
			if (drillSound != null)
			{
				SoundManager.instance.PlaySound(drillSound, theTransform.position);
			}
			yield return new WaitForSeconds(drillTime);
			SendBossDamage(iCollider);
			yield return new WaitForSeconds(timeBetweenDrills);
		}
		DestroyWeapon();
	}
}
