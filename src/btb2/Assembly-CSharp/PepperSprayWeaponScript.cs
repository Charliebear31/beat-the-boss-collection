using System.Collections;
using UnityEngine;

public class PepperSprayWeaponScript : SlashWeaponScript
{
	public GameObject button;

	public float[] timePerSpray = new float[2] { 2f, 3.5f };

	protected float sprayTimer;

	protected bool isSpraying;

	public ParticleSystem sprayPS;

	public AudioClip spraySound;

	public Color setBossToColour = Color.red;

	public float minDistanceAwayToRotate = 0.03f;

	public bool flipWeaponAction = true;

	protected bool onRight;

	protected float flipCoolDownTimer;

	public float flipCoolDownTime = 0.3f;

	public float[] chanceOfCry = new float[2] { 0.1f, 0.2f };

	private bool hasStarted;

	protected override void Update()
	{
		base.Update();
		if (isSpraying)
		{
			sprayTimer += Time.deltaTime;
			if (sprayTimer >= timePerSpray[base.weaponLevelInInt])
			{
				StartCoroutine(stopAndStartSpraying());
			}
		}
		flipCoolDownTimer -= Time.deltaTime;
		GameObject gameObject = PlayScene.instance.GetBoss().head.gameObject;
		Vector3 forward = gameObject.transform.position + Vector3.up * -0.2f - base.transform.position;
		Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		if (!(forward.sqrMagnitude > minDistanceAwayToRotate))
		{
			return;
		}
		base.transform.rotation = rotation;
		if (!flipWeaponAction)
		{
			return;
		}
		if (base.transform.position.x > gameObject.transform.position.x)
		{
			if (onRight && flipCoolDownTimer <= 0f)
			{
				onRight = false;
				Vector3 localScale = base.transform.localScale;
				localScale.x *= -1f;
				dragOffset.x *= -1f;
				base.transform.localScale = localScale;
				flipCoolDownTimer = flipCoolDownTime;
			}
		}
		else if (!onRight && flipCoolDownTimer <= 0f)
		{
			onRight = true;
			Vector3 localScale2 = base.transform.localScale;
			localScale2.x *= -1f;
			dragOffset.x *= -1f;
			base.transform.localScale = localScale2;
			flipCoolDownTimer = flipCoolDownTime;
		}
	}

	public override void DoSlash(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos)
	{
		Vector3 to = iEndedPos;
		to.z = -0.54f;
		Vector3 vector = new Vector3(dragOffset.x, dragOffset.y, 0f);
		to += base.transform.rotation * dragOffset;
		base.gameObject.transform.position = Vector3.Lerp(base.gameObject.transform.position, to, 0.5f);
		if (!isSpraying && !hasStarted)
		{
			hasStarted = true;
			StartCoroutine(startSpraying());
		}
	}

	protected IEnumerator startSpraying()
	{
		float duration = 0.2f;
		GHTool.MoveBy(button, 0.03f * (button.transform.localRotation * Vector3.left), duration);
		yield return new WaitForSeconds(duration);
		sprayPS.enableEmission = true;
		sprayPS.Play();
		sprayTimer = 0f;
		isSpraying = true;
		if (spraySound != null)
		{
			GHTool.PlaySound(spraySound, base.transform.position);
		}
	}

	protected IEnumerator stopAndStartSpraying()
	{
		isSpraying = false;
		sprayPS.enableEmission = false;
		float duration = 0.2f;
		GHTool.MoveBy(button, 0.03f * (button.transform.localRotation * Vector3.right), duration);
		yield return new WaitForSeconds(duration);
		yield return new WaitForSeconds(duration * 2f);
		StartCoroutine(startSpraying());
	}

	protected override void OnTriggerEnter(Collider icollider)
	{
		if (!isSpraying)
		{
			return;
		}
		if (isSlashing && explosionCoolDownTimer <= 0f)
		{
			GameObject gameObject = icollider.gameObject;
			explosionCoolDownTimer = explosionCoolDown;
			if (gameObject.tag == "BodyPart" || !canOnlySlashBoss)
			{
				Vector3 velocity = icollider.rigidbody.velocity;
				if (velocity.y <= explosionForce)
				{
					velocity.y = explosionForce;
				}
				else
				{
					velocity.y += explosionForce;
				}
				if (!gameObject.rigidbody.isKinematic)
				{
					gameObject.rigidbody.velocity = velocity;
				}
				if (explosionPSOnBossPrefab[base.weaponLevelInInt] != null)
				{
					DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, icollider.transform.position);
				}
				if (gameObject.tag == "BodyPart")
				{
					GHTool.PlaySound(collideBossSounds, base.transform.position);
					SendBossDamage(gameObject.GetComponent<BodyPart>());
					if (gameObject.name == "body")
					{
						if (!gameObject.rigidbody.isKinematic)
						{
							gameObject.rigidbody.velocity = velocity * 2f;
						}
					}
					else
					{
						GameObject gameObject2 = PlayScene.instance.GetBoss().body.gameObject;
						if (!gameObject2.rigidbody.isKinematic)
						{
							gameObject2.rigidbody.velocity = velocity;
						}
					}
					PlayScene.instance.GetBoss().changeBossColourTowards(setBossToColour, 0.03f);
					if (Random.value < chanceOfCry[base.weaponLevelInInt])
					{
						PlayScene.instance.GetBoss().PlayBossCryAction();
					}
				}
			}
		}
		icollider.enabled = false;
		icollider.enabled = true;
	}

	protected void OnTriggerStay(Collider iCollider)
	{
		OnTriggerEnter(iCollider);
	}
}
