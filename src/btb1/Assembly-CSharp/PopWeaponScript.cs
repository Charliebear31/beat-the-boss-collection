using System.Collections;
using UnityEngine;

public class PopWeaponScript : FruitWeaponScript
{
	public const float CHANCE_EXPLODE = 0.3f;

	private bool popped;

	public float homingForce = 50f;

	public float homingRotateSpeed = 300f;

	public GameObject cokeParticle;

	public GameObject orangeParticle;

	public GameObject spriteParticle;

	public GameObject psContainer;

	private bool alreadyHitBoss;

	private int maxFlyUpCount = 4;

	private bool canFlyUp = true;

	private float flyCoolDown = 0.05f;

	private bool canBounce = true;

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
	}

	protected override void Update()
	{
		base.Update();
	}

	private IEnumerator RotateSoon()
	{
		yield return new WaitForSeconds(0.1f);
		Quaternion rotation = Quaternion.FromToRotation(bossBody.transform.position, base.transform.position);
		rotation.x = 0f;
		rotation.y = 0f;
		base.transform.rotation = rotation;
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (!(sqrMagnitude >= velocityToExplode))
		{
			return;
		}
		if (!popped)
		{
			popped = true;
			GHUtility.PlaySound(Sound.soundPopFly);
			GameController.instance.InstantiatePS(prefabExplosion, base.transform.position, Quaternion.identity);
			bounceTowardsBoss();
			base.gameObject.GetComponent<AutoDestroyObject>().ResetDestroyTimer(10f);
			bounceTowardsBoss();
			StartCoroutine(DoRandomBounces());
		}
		else if (!alreadyHitBoss)
		{
			if (collision.gameObject.tag == "BodyPart")
			{
				alreadyHitBoss = true;
				SendBossDamage(collision);
				FlyUp();
			}
			else
			{
				bounceTowardsBoss();
			}
		}
		else
		{
			FlyUp();
		}
	}

	private IEnumerator DoRandomBounces()
	{
		while (true)
		{
			yield return new WaitForSeconds(3f);
			SmallFlyUp();
		}
	}

	private IEnumerator CanFlyUpIEnum()
	{
		yield return new WaitForSeconds(flyCoolDown);
		canFlyUp = true;
	}

	private void FlyUp()
	{
		if (maxFlyUpCount > 0 && canFlyUp)
		{
			maxFlyUpCount--;
			float num = 100f * base.gameObject.rigidbody.mass;
			base.gameObject.rigidbody.AddForce(new Vector3(0f, 1f, 0f) * num, ForceMode.Force);
			base.gameObject.rigidbody.AddTorque(0f, 0f, 5000f);
			canFlyUp = false;
			StartCoroutine(CanFlyUpIEnum());
		}
	}

	private void SmallFlyUp()
	{
		float num = 70f * base.gameObject.rigidbody.mass;
		base.gameObject.rigidbody.AddForce(new Vector3(0f, 1f, 0f) * num, ForceMode.Force);
		float num2 = 1f;
		if ((double)Random.value < 0.5)
		{
			num2 = -1f;
		}
		base.gameObject.rigidbody.AddTorque(0f, 0f, 3000f * num2);
		canFlyUp = false;
		if (Random.value < 0.5f)
		{
			GHUtility.PlaySound(Sound.soundImpact11, base.transform.position, 0.5f);
		}
		else
		{
			GHUtility.PlaySound(Sound.soundPopFly, base.transform.position, 0.5f);
		}
	}

	private IEnumerator CanBounceIEnum()
	{
		yield return new WaitForSeconds(flyCoolDown);
		canBounce = true;
	}

	private void bounceTowardsBoss()
	{
		if (canBounce)
		{
			float num = 800f * base.gameObject.rigidbody.mass;
			base.gameObject.rigidbody.AddForce((bossBody.transform.position - base.transform.position).normalized * num, ForceMode.Force);
			StartCoroutine(RotateSoon());
			GameObject gameObject = null;
			if (randomImageIndex == 1 || randomImageIndex == -1)
			{
				gameObject = Object.Instantiate(cokeParticle, Vector3.zero, Quaternion.identity) as GameObject;
			}
			else if (randomImageIndex == 0)
			{
				gameObject = Object.Instantiate(spriteParticle, Vector3.zero, Quaternion.identity) as GameObject;
			}
			else if (randomImageIndex == 2)
			{
				gameObject = Object.Instantiate(orangeParticle, Vector3.zero, Quaternion.identity) as GameObject;
			}
			gameObject.transform.parent = psContainer.transform;
			gameObject.transform.localPosition = Vector3.zero;
			canBounce = false;
			StartCoroutine(CanBounceIEnum());
		}
	}
}
