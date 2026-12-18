using System.Collections;
using UnityEngine;

public class FireExtinguisherWeaponScript : SlashWeaponScript
{
	public float[] timePerSpray = new float[2] { 2f, 3.5f };

	protected float sprayTimer;

	protected bool isSpraying;

	public Color setBossToColour = Color.red;

	public float minDistanceAwayToRotate = 0.03f;

	public bool flipWeaponAction = true;

	protected bool onRight;

	protected float flipCoolDownTimer;

	public float flipCoolDownTime = 0.3f;

	protected bool Switch = true;

	public float[] chanceOfCry = new float[2] { 0.1f, 0.2f };

	public GameObject[] prefabRemainsOnHead;

	public GameObject[] prefabRemainsOnBody;

	public GameObject Handle;

	protected float remainScale = 1f;

	protected float randomPos = 0.1f;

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
		Vector3 b = iEndedPos;
		b.z = -0.54f;
		Vector3 vector = new Vector3(dragOffset.x, dragOffset.y, 0f);
		b += base.transform.rotation * dragOffset;
		base.gameObject.transform.position = Vector3.Lerp(base.gameObject.transform.position, b, 0.5f);
		if (!isSpraying && !hasStarted)
		{
			hasStarted = true;
			StartCoroutine(startSpraying());
		}
	}

	protected IEnumerator startSpraying()
	{
		float duration = 0.12f;
		GHTool.MoveBy(Handle, 0.03f * (Handle.transform.localRotation * Vector3.left), duration);
		yield return new WaitForSeconds(duration);
		sprayTimer = 0f;
		isSpraying = true;
	}

	protected IEnumerator stopAndStartSpraying()
	{
		isSpraying = false;
		float duration = 0.12f;
		yield return new WaitForSeconds(duration);
		yield return new WaitForSeconds(duration * 2f);
		StartCoroutine(startSpraying());
	}

	protected void OnTriggerStay(Collider iCollider)
	{
		GameObject gameObject = iCollider.gameObject;
		float randomScale = 1f;
		float num = 0.1f;
		if (Random.value < 0.3f)
		{
			if (gameObject.tag == "Head")
			{
				ShowFruitRemains(prefabRemainsOnHead, iCollider.gameObject.transform.position, iCollider.gameObject, randomScale, num);
			}
			if (gameObject.tag == "BodyPart" && prefabRemainsOnHead != null)
			{
				randomScale = 0.5f;
				num = 0.05f;
				ShowFruitRemains(prefabRemainsOnHead, iCollider.gameObject.transform.position, iCollider.gameObject, randomScale, num);
			}
		}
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
		}
		FlammableScript component = iCollider.gameObject.GetComponent<FlammableScript>();
		if (component != null && component.isOnFire)
		{
			if (GameModel.isTestMode)
			{
				Debug.Log("put out fire");
			}
			component.PutOutFire();
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia23, 1);
		}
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
			float randomScale = 1f;
			float num = 0.1f;
			if (gameObject.tag == "Head")
			{
				ShowFruitRemains(prefabRemainsOnHead, icollider.gameObject.transform.position, icollider.gameObject, randomScale, num);
			}
			if (gameObject.tag == "BodyPart" && prefabRemainsOnHead != null)
			{
				randomScale = 0.5f;
				num = 0.05f;
				ShowFruitRemains(prefabRemainsOnHead, icollider.gameObject.transform.position, icollider.gameObject, randomScale, num);
			}
			if (gameObject.tag == "BodyPart" || !canOnlySlashBoss)
			{
				Vector3 velocity = icollider.GetComponent<Rigidbody>().velocity;
				if (velocity.y <= explosionForce)
				{
					velocity.y = explosionForce;
				}
				else
				{
					velocity.y += explosionForce;
				}
				if (!gameObject.GetComponent<Rigidbody>().isKinematic)
				{
					gameObject.GetComponent<Rigidbody>().velocity = velocity;
				}
				if (explosionPSOnBossPrefab[base.weaponLevelInInt] != null)
				{
					DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, icollider.transform.position);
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
							gameObject.GetComponent<Rigidbody>().velocity = velocity * 2f;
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
			}
		}
		icollider.enabled = false;
		icollider.enabled = true;
	}

	protected virtual void ShowFruitRemains(GameObject[] iRemains, Vector3 iPos, GameObject iObjectToAttach, float randomScale, float randomPos)
	{
		if (iRemains != null && iRemains.Length != 0)
		{
			Vector3 position = new Vector3(Random.Range(iPos.x - randomPos, iPos.x + randomPos), Random.Range(iPos.y - randomPos, iPos.y + randomPos), -0.51026f);
			int num = (int)((float)iRemains.Length * Random.value);
			GameObject gameObject = Object.Instantiate(iRemains[num], position, Quaternion.identity);
			float angle = Random.value * 360f;
			gameObject.transform.Rotate(Vector3.forward, angle);
			gameObject.transform.parent = iObjectToAttach.transform;
		}
	}
}
