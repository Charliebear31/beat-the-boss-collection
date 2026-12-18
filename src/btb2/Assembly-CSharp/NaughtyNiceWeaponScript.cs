using System;
using UnityEngine;

public class NaughtyNiceWeaponScript : ArrowWeaponScript
{
	public bool isNaughty;

	public GameObject[] collisionPrefab;

	public GameObject fireForCoal;

	public float probabilityForFireOnCoal = 0.3f;

	public float probabilityForPresant = 0.1f;

	public float[] burnCoolDownTime = new float[2] { 1f, 1f };

	protected float burnCoolDownTimer;

	protected float betweenSoundsTimer;

	public float betweenSoundsTime = 1f;

	public float hangTime;

	public float startHangTime;

	public GameObject fireExplosionPrefab;

	public AudioClip fireHitSound;

	protected bool isFire;

	protected bool isPresent;

	protected override void Start()
	{
		base.Start();
		Vector3 position = base.transform.position;
		position.x += UnityEngine.Random.Range(-0.4f, 0.4f);
		position.y = PlayScene.instance.getStageRoofY();
		base.transform.position = position;
		base.transform.rotation = Quaternion.identity;
		Vector3 eulerAngles = Quaternion.identity.eulerAngles;
		eulerAngles.x = -90f;
		eulerAngles.y = UnityEngine.Random.Range(-90, 90);
		foreach (Transform item in base.transform)
		{
			GHTool.RotateTo(item.gameObject, eulerAngles, 0f);
		}
		base.rigidbody.velocity = new Vector3(0f, -5f, 0f);
		if (isNaughty)
		{
			if (base.weaponLevelInInt == 1 && UnityEngine.Random.value < probabilityForFireOnCoal && fireForCoal != null)
			{
				fireForCoal.SetActive(value: true);
				isFire = true;
				SpinningTorchFlameScript component = fireForCoal.GetComponent<SpinningTorchFlameScript>();
				if (component == null)
				{
					Debug.Log(" no flame");
				}
				component.flameTriggerDelegate = (SpinningTorchFlameScript.FlameTriggerDelegate)Delegate.Combine(component.flameTriggerDelegate, new SpinningTorchFlameScript.FlameTriggerDelegate(FlameTriggerHelper));
			}
			base.rigidbody.AddTorque(Vector3.forward * UnityEngine.Random.Range(100, 150));
			PlayScene.instance.GetBoss().PlaySurpriseAction();
			return;
		}
		base.rigidbody.AddTorque(Vector3.forward * UnityEngine.Random.Range(50, 100));
		if (base.weaponLevelInInt == 1 && UnityEngine.Random.value < probabilityForPresant)
		{
			isPresent = true;
			if (UnityEngine.Random.value < 0.5f)
			{
				GHTool.SwitchImageTo(base.gameObject, "Present1");
			}
			else
			{
				GHTool.SwitchImageTo(base.gameObject, "Present2");
			}
		}
		else if (UnityEngine.Random.value < 0.5f)
		{
			GHTool.SwitchImageTo(base.gameObject, "Candy1");
		}
		else
		{
			GHTool.SwitchImageTo(base.gameObject, "Candy2");
		}
		if (UnityEngine.Random.value < 0.5f)
		{
			PlayScene.instance.GetBoss().PlayLaughShort0Action();
		}
		else
		{
			PlayScene.instance.GetBoss().PlayLaughShort1Action();
		}
	}

	protected override void Update()
	{
		base.Update();
		burnCoolDownTimer -= Time.deltaTime;
		betweenSoundsTimer -= Time.deltaTime;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		Transform transform = iCollision.transform;
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (!hasAttached && willAttachToBoss)
			{
				hasAttached = true;
				hasStabbedBoss = true;
			}
			if (PlayScene.instance.IsBackWall(transform.position))
			{
			}
			base.OnCollisionEnter(iCollision);
			Vector3 position = base.transform.position;
			position.z += 0.1f;
			base.transform.position = position;
		}
		else if (iCollision.gameObject.tag == GHConst.TAG_WALL || doWallExplosionOnOthers)
		{
			if (!hasAttached && willAttachToWall && canCollideWall)
			{
				hasAttached = true;
				GHTool.PlaySound(collideWallSounds[0]);
			}
		}
		else if (!hasAttached && willAttachToWall && canCollideWall)
		{
			hasAttached = true;
			GHTool.PlaySound(collideWallSounds[0]);
		}
		if (hasAttached)
		{
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				if (isPresent)
				{
					DoExplosion(collisionPrefab[2], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
				}
				else if (isNaughty)
				{
					if (!isFire)
					{
						DoExplosion(collisionPrefab[0], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
					}
				}
				else
				{
					DoExplosion(collisionPrefab[1], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
				}
				Vector3 localPosition = PlayScene.instance.GetBoss().transform.localPosition;
				if (UnityEngine.Random.value <= 0.25f)
				{
					localPosition.x += 0.1f;
					localPosition.y -= 0.1f;
				}
				else if (UnityEngine.Random.value > 0.25f && UnityEngine.Random.value <= 0.5f)
				{
					localPosition.x -= 0.1f;
					localPosition.y += 0.1f;
				}
				else if (UnityEngine.Random.value > 0.5f && UnityEngine.Random.value <= 0.75f)
				{
					localPosition.x += 0.1f;
					localPosition.y += 0.1f;
				}
				PlayScene.instance.GetBoss().AttachToBoss(base.gameObject, iCollision.gameObject);
				if (isNaughty)
				{
					float value = UnityEngine.Random.value;
					if (value < 0.5f)
					{
						GHTool.SwitchImageTo(base.gameObject, "CoalRemains1");
					}
					else
					{
						GHTool.SwitchImageTo(base.gameObject, "CoalRemains2");
					}
				}
				else if (UnityEngine.Random.value < 0.5f)
				{
					GHTool.SwitchImageTo(base.gameObject, "CandyRemains1");
				}
				else
				{
					GHTool.SwitchImageTo(base.gameObject, "CandyRemains2");
				}
				Vector3 localPosition2 = localPosition;
				localPosition2.z = -0.54f;
				base.gameObject.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
				base.gameObject.transform.localPosition = localPosition2;
			}
			else
			{
				UnityEngine.Object.Destroy(base.gameObject.rigidbody);
				theTransform.parent = iCollision.transform;
				Vector3 point = iCollision.contacts[iCollision.contacts.Length - 1].point;
				if (iCollision.gameObject.tag == GHConst.TAG_WALL)
				{
					float num = UnityEngine.Random.Range(0.05f, 0.14f);
					point.y += num;
				}
				point.z += 0.03f;
				theTransform.position = point;
				theTransform.rotation = initialRotation;
				if (destroyColliderAfterStabbed)
				{
					base.gameObject.collider.enabled = false;
				}
			}
		}
		if (destroyAfterExplosion)
		{
			DestroyWeapon();
		}
		if (!(iCollision.gameObject.tag == GHConst.TAG_WALL))
		{
		}
	}

	protected virtual void FlameTriggerHelper(Collider iCollider)
	{
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (startHangTime == 0f)
			{
				startHangTime = Time.time;
			}
			hangTime += Time.time - startHangTime;
			startHangTime = Time.time;
			if (hangTime >= 10f && GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective58).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective58);
			}
			if (UnityEngine.Random.value < 0.2f)
			{
				SendBossDamage(iCollider.gameObject.GetComponent<BodyPart>());
			}
			burnCoolDownTimer = burnCoolDownTime[base.weaponLevelInInt];
			if (fireExplosionPrefab != null)
			{
				DoExplosion(fireExplosionPrefab, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
			}
		}
	}
}
