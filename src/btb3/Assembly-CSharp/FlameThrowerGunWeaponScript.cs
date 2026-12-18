using UnityEngine;

public class FlameThrowerGunWeaponScript : SlashWeaponScript
{
	protected bool isSpraying;

	public GameObject Flame;

	public Color setBossToColour = Color.red;

	public float minDistanceAwayToRotate = 0.03f;

	public bool flipWeaponAction = true;

	protected bool onRight;

	protected float flipCoolDownTimer;

	public float flipCoolDownTime = 0.3f;

	private bool hasStarted;

	protected override void Update()
	{
		base.Update();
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
				if (Flame != null)
				{
					Quaternion localRotation = Flame.transform.localRotation;
					localRotation.y = 0f;
					Flame.transform.localRotation = localRotation;
				}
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
			if (Flame != null)
			{
				Quaternion localRotation2 = Flame.transform.localRotation;
				localRotation2.y = 180f;
				Flame.transform.localRotation = localRotation2;
			}
			Vector3 localScale2 = base.transform.localScale;
			localScale2.x *= -1f;
			dragOffset.x *= -1f;
			base.transform.localScale = localScale2;
			flipCoolDownTimer = flipCoolDownTime;
		}
	}

	protected override void OnTriggerEnter(Collider icollider)
	{
	}

	protected void OnTriggerStay(Collider iCollider)
	{
		GameObject gameObject = iCollider.gameObject;
		if (gameObject.tag == "BodyPart")
		{
			Vector3 velocity = iCollider.GetComponent<Rigidbody>().velocity;
			float y = PlayScene.instance.GetBoss().head.transform.localPosition.y;
			float x = PlayScene.instance.GetBoss().head.transform.localPosition.x;
			float y2 = base.gameObject.transform.localPosition.y;
			float x2 = base.gameObject.transform.localPosition.x;
			if (x2 > x)
			{
				velocity.x = -1f;
			}
			else
			{
				velocity.x = 1f;
			}
			if (y2 > y)
			{
				velocity.y = 1f;
			}
			else
			{
				velocity.y = 1f;
			}
			if (!gameObject.GetComponent<Rigidbody>().isKinematic && !PlayScene.instance.GetBoss().IsBossDead())
			{
				gameObject.GetComponent<Rigidbody>().velocity = velocity;
			}
			if (gameObject.tag == "BodyPart")
			{
				if (collideBossSounds != null)
				{
					SoundManager.instance.PlaySound(collideBossSounds, base.transform.position);
				}
				SendBossDamage(gameObject.GetComponent<BodyPart>());
				if (gameObject.name == "body")
				{
					if (!gameObject.GetComponent<Rigidbody>().isKinematic)
					{
						gameObject.GetComponent<Rigidbody>().velocity = velocity;
					}
				}
				else
				{
					GameObject gameObject2 = PlayScene.instance.GetBoss().body.gameObject;
					if (!gameObject2.GetComponent<Rigidbody>().isKinematic)
					{
						gameObject2.GetComponent<Rigidbody>().velocity = velocity;
					}
				}
			}
			iCollider.enabled = false;
			iCollider.enabled = true;
		}
		FlammableScript component = iCollider.gameObject.GetComponent<FlammableScript>();
		if (component != null && !component.isOnFire)
		{
			component.SetOnFire();
		}
	}
}
