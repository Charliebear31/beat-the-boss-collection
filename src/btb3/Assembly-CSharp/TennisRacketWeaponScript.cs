using System.Collections;
using UnityEngine;

public class TennisRacketWeaponScript : MeleeWeaponScript
{
	public AudioClip hitSound;

	public AudioClip tennisBallHitSound;

	public AudioClip tennisRacketTearingSound;

	public GameObject TennisBall;

	public GameObject Net;

	public GameObject NetImage;

	private BossScript BS;

	protected float sphereColliderRadius;

	protected bool hasShrinkCollider;

	protected float defaultZpos;

	protected float tempScaleNetImagez;

	protected bool canThrowTennisBall = true;

	protected ConfigurableJoint joint;

	protected bool isBossAttached;

	protected bool attached;

	protected bool isClockwise;

	protected bool isAntiClockwise;

	protected bool IsBeingDragged;

	protected int HitCounter;

	public GameObject tennisRacketExplodePs;

	public GameObject tennisRacketHitPs;

	protected float angularVelocity;

	protected float velocity1;

	protected float lastX;

	protected float velocity;

	protected float MAX_ANGLE = 50f;

	public float MIN_VELOCITY_TO_FLIP = 4f;

	protected override void Start()
	{
		base.Start();
		TennisBall.GetComponent<Rigidbody>().GetComponent<Collider>().enabled = true;
		HitCounter = 0;
		isBossAttached = false;
		tempScaleNetImagez = NetImage.transform.localPosition.z;
		BS = PlayScene.instance.GetBoss();
		SphereCollider component = Net.transform.GetComponent<SphereCollider>();
		sphereColliderRadius = component.radius;
		base.transform.position = new Vector3(base.transform.position.x, base.transform.position.y, -0.49f);
	}

	protected virtual void OnDragEnd()
	{
		IsBeingDragged = false;
		GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)56;
		GetComponent<Rigidbody>().AddTorque(Vector3.forward * 25f);
	}

	protected virtual void OnDragMoved()
	{
	}

	protected virtual void OnDragBegin()
	{
		IsBeingDragged = true;
		GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)120;
		if (PlayScene.instance.GetBoss().head.transform.localPosition.x > base.gameObject.transform.localPosition.x)
		{
			theTransform.rotation = Quaternion.Euler(0f, 0f, 30f);
		}
		else
		{
			theTransform.rotation = Quaternion.Euler(0f, 0f, 330f);
		}
	}

	protected override void Update()
	{
		float f = (velocity = (lastX - base.transform.position.x) / Time.deltaTime);
		if (velocity > MAX_ANGLE)
		{
			velocity = MAX_ANGLE;
		}
		else if (velocity < 0f - MAX_ANGLE)
		{
			velocity = 0f - MAX_ANGLE;
		}
		if (Mathf.Abs(f) > MIN_VELOCITY_TO_FLIP)
		{
			lastX = base.transform.position.x;
			base.transform.Rotate(new Vector3(0f, 0f, 1f), velocity);
		}
		base.Update();
		if (dragScript == null)
		{
			Debug.Log("The DragScript is Null");
		}
		if (IsBeingDragged)
		{
			if (dragScript.isBeingDragged)
			{
				OnDragMoved();
			}
			else
			{
				OnDragEnd();
			}
		}
		else if (dragScript.isBeingDragged)
		{
			OnDragBegin();
		}
		float sqrMagnitude = GetComponent<Rigidbody>().velocity.sqrMagnitude;
		angularVelocity = GetComponent<Rigidbody>().angularVelocity.z;
		velocity1 = sqrMagnitude;
		if (angularVelocity < 0f)
		{
			angularVelocity *= -1f;
		}
		if (GetComponent<Rigidbody>().angularVelocity.z > 0f)
		{
			isClockwise = false;
			isAntiClockwise = true;
		}
		else
		{
			isClockwise = true;
			isAntiClockwise = false;
		}
		if (isBossAttached && joint == null)
		{
			isBossAttached = false;
			HitCounter = 0;
			hasShrinkCollider = false;
			GHTool.SwitchImageTo(NetImage, "TennisRacketFront_tmp");
			Vector3 localPosition = NetImage.transform.localPosition;
			localPosition.z = tempScaleNetImagez;
			NetImage.transform.localPosition = localPosition;
			Vector3 localPosition2 = base.gameObject.transform.localPosition;
			localPosition2.z = defaultZpos;
			base.gameObject.transform.localPosition = localPosition2;
			SphereCollider component = Net.transform.GetComponent<SphereCollider>();
			component.radius = sphereColliderRadius;
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		float sqrMagnitude = GetComponent<Rigidbody>().velocity.sqrMagnitude;
		float magnitude = GetComponent<Rigidbody>().angularVelocity.magnitude;
		base.OnCollisionEnter(iCollision);
		bool flag = false;
		ContactPoint[] contacts = iCollision.contacts;
		foreach (ContactPoint contactPoint in contacts)
		{
			if (contactPoint.thisCollider.name == "Net")
			{
				flag = true;
			}
		}
		bool flag2 = false;
		ContactPoint[] contacts2 = iCollision.contacts;
		foreach (ContactPoint contactPoint2 in contacts2)
		{
			if (contactPoint2.thisCollider.name == "Handle")
			{
				flag2 = true;
			}
		}
		if (iCollision.gameObject.name == "head" && sqrMagnitude > 7f)
		{
			if (sqrMagnitude > 10f)
			{
				if (tennisRacketHitPs != null && !PlayScene.instance.GetBoss().IsBossDead())
				{
					DoExplosion(tennisRacketHitPs, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
				}
				if (hitSound != null)
				{
					SoundManager.instance.PlaySound(hitSound, base.transform.position);
				}
				HitCounter++;
			}
			if (iCollision.gameObject.name == "head" && HitCounter > 2 && Random.value > 0.2f && canThrowTennisBall && GetComponent<Rigidbody>() != null)
			{
				canThrowTennisBall = false;
				StartCoroutine(spurtBall(GetComponent<Rigidbody>().position, GetComponent<Rigidbody>().velocity, 0.15f));
			}
		}
		if (HitCounter > 10 && flag && Random.value < 0.4f)
		{
			shrinkNetCollider();
		}
		if (!flag || isBossAttached || !(iCollision.gameObject.name == "head") || !(sqrMagnitude > 1f) || !(velocity1 < 300f) || !(BS.head != null))
		{
			return;
		}
		BossScript boss = PlayScene.instance.GetBoss();
		if (boss != null && hasShrinkCollider && !PlayScene.instance.GetBoss().IsBossDead())
		{
			if (GetExplosionPrefabOnBoss() != null)
			{
				PlayScene.instance.InstantiateManagedGO(GetExplosionPrefabOnBoss(), base.transform.position, base.transform.rotation);
			}
			base.gameObject.GetComponent<Rigidbody>().isKinematic = true;
			GHTool.SwitchImageTo(NetImage, "TennisRacketFrontTorn_tmp");
			defaultZpos = base.gameObject.transform.localPosition.z;
			Vector3 localPosition = boss.head.transform.localPosition;
			Quaternion identity = Quaternion.identity;
			if (isClockwise)
			{
				localPosition.y += 0.02f;
				localPosition.x -= 0.25f;
				identity.eulerAngles = new Vector3(PlayScene.instance.GetBoss().head.transform.localEulerAngles.x, PlayScene.instance.GetBoss().head.transform.localEulerAngles.y, PlayScene.instance.GetBoss().head.transform.localEulerAngles.z + 270f);
			}
			else
			{
				localPosition.y += 0.05f;
				localPosition.x += 0.25f;
				identity.eulerAngles = new Vector3(PlayScene.instance.GetBoss().head.transform.localEulerAngles.x, PlayScene.instance.GetBoss().head.transform.localEulerAngles.y, PlayScene.instance.GetBoss().head.transform.localEulerAngles.z);
			}
			HitCounter = 0;
			base.gameObject.transform.rotation = identity;
			Vector3 position = Net.transform.position;
			position.y += -0.19f;
			position.x += 0.013f;
			position.z = boss.head.transform.position.z;
			boss.head.transform.position = position;
			joint = base.gameObject.AddComponent<ConfigurableJoint>();
			joint.xMotion = ConfigurableJointMotion.Locked;
			joint.yMotion = ConfigurableJointMotion.Locked;
			joint.zMotion = ConfigurableJointMotion.Locked;
			joint.angularXMotion = ConfigurableJointMotion.Locked;
			joint.angularYMotion = ConfigurableJointMotion.Locked;
			joint.angularZMotion = ConfigurableJointMotion.Locked;
			if (tennisRacketExplodePs != null)
			{
				DoExplosion(tennisRacketExplodePs, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			}
			if (BS.head != null)
			{
				joint.connectedBody = BS.head.GetComponent<Rigidbody>();
			}
			Vector3 localPosition2 = NetImage.transform.localPosition;
			localPosition2.z = -0.02f;
			NetImage.transform.localPosition = localPosition2;
			if (tennisRacketTearingSound != null)
			{
				SoundManager.instance.PlaySound(tennisRacketTearingSound, base.transform.position);
			}
			StartCoroutine(CanAttachAgainSoon());
		}
	}

	private void shrinkNetCollider()
	{
		hasShrinkCollider = true;
		SphereCollider component = Net.transform.GetComponent<SphereCollider>();
		component.radius = 0.01f;
	}

	private IEnumerator CanAttachAgainSoon()
	{
		GetComponent<Rigidbody>().isKinematic = false;
		yield return new WaitForSeconds(3f);
		if (joint != null)
		{
			joint.breakForce = 300f;
			joint.breakTorque = 100f;
		}
		if (joint != null)
		{
			isBossAttached = true;
		}
	}

	private IEnumerator SetAttachedToFalse()
	{
		yield return new WaitForSeconds(1f);
	}

	private IEnumerator spurtBall(Vector3 position, Vector3 velocity, float delay)
	{
		yield return new WaitForSeconds(delay);
		float height = PlayScene.instance.mainCamera.orthographicSize;
		float width = PlayScene.instance.mainCamera.aspect * height;
		Vector3 tempPos = new Vector3(0f - width, height, base.gameObject.transform.localPosition.z);
		if (Random.value > 0.5f)
		{
			tempPos = new Vector3(width, height, base.gameObject.transform.localPosition.z);
		}
		GameObject brainGO = PlayScene.instance.InstantiateManagedGO(TennisBall, tempPos, Quaternion.identity);
		if (brainGO != null && BS.body != null)
		{
			brainGO.GetComponent<Rigidbody>().AddForce((BS.body.transform.position - brainGO.transform.position) * 300f, ForceMode.Force);
		}
		brainGO.GetComponent<Rigidbody>().AddTorque(Vector3.forward * 5f);
		StartCoroutine(tennnisBallCoolDown());
	}

	private IEnumerator tennnisBallCoolDown()
	{
		yield return new WaitForSeconds(2f);
		canThrowTennisBall = true;
		TennisBall.GetComponent<Rigidbody>().GetComponent<Collider>().enabled = true;
	}
}
