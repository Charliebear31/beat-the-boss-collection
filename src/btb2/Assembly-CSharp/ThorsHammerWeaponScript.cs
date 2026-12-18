using System.Collections;
using UnityEngine;

public class ThorsHammerWeaponScript : SwordActionMeleeWeaponScript
{
	public float pickUpSpeed = 2f;

	public float maxAngularVelocity = 50f;

	public float delaySpinFor = 1f;

	public float homingForce = 100f;

	public float enterForce = 75f;

	public float homingRotateSpeed = 0.1f;

	public AudioClip groundContact;

	public GameObject groundDust;

	public float[] triggerDelay;

	protected Transform bossTran;

	protected Transform hammerTran;

	protected float newHammerAngVelZ;

	protected Vector3 newHammerAngVel;

	protected bool spinClockwise;

	protected SpringJoint HammerToHand;

	protected bool canSpin;

	protected bool ishoming;

	protected bool firstFall;

	protected float deltaHomingForce;

	protected float deltaEnterForce;

	protected bool triggerOn;

	protected override void Start()
	{
		base.Start();
		triggerOn = true;
		bossTran = PlayScene.instance.GetBossBodyTransform();
		hammerTran = base.gameObject.rigidbody.transform;
		newHammerAngVel = hammerTran.rigidbody.angularVelocity;
		newHammerAngVelZ = 0f;
		canSpin = false;
		ishoming = false;
		firstFall = true;
		deltaHomingForce = homingForce * base.rigidbody.mass;
		deltaEnterForce = homingForce * base.rigidbody.mass;
		Vector3 position = hammerTran.position;
		position.y = PlayScene.instance.getStageRoofY() - 0.2f;
		hammerTran.position = position;
		hammerTran.rigidbody.velocity = Vector3.zero;
		Vector3 eulerAngles = hammerTran.rotation.eulerAngles;
		eulerAngles.z = 180f;
		GHTool.RotateTo(base.gameObject, eulerAngles, 0f);
		base.rigidbody.freezeRotation = true;
		base.rigidbody.AddForce(Vector3.down * deltaEnterForce, ForceMode.Force);
		base.rigidbody.mass = 10000f;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		bool flag = false;
		StopCoroutine("DelaySetToKinamatic");
		float sqrMagnitude = base.gameObject.rigidbody.velocity.sqrMagnitude;
		if (!firstFall && !IsBeingDragged && iCollision.gameObject.tag == GHConst.TAG_BODY_PART && sqrMagnitude >= hitBossVelocitySquare)
		{
			flag = true;
		}
		if (ishoming || firstFall)
		{
			base.OnCollisionEnter(iCollision);
			newHammerAngVelZ = 0f;
			base.rigidbody.angularVelocity = Vector3.zero;
			if (spinClockwise)
			{
				spinClockwise = false;
			}
			else
			{
				spinClockwise = true;
			}
			if (GetComponent<AudioRepeatScript>().IsPlaying())
			{
				GetComponent<AudioRepeatScript>().StopLoop();
			}
		}
		if (iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			if (firstFall)
			{
				base.rigidbody.isKinematic = true;
				base.rigidbody.freezeRotation = false;
				base.rigidbody.constraints = (RigidbodyConstraints)48;
				firstFall = false;
				GHTool.PlaySound(groundContact, hammerTran.position);
				Vector3 position = hammerTran.position;
				position.z -= 1f;
				if (groundDust != null)
				{
					PlayScene.instance.InstantiateManagedGO(groundDust, hammerTran.position, Quaternion.identity);
				}
				base.rigidbody.mass = 15f;
			}
			else
			{
				StartCoroutine("DelaySetToKinamatic", 1f);
			}
		}
		if (flag)
		{
			StopCoroutine("DelaySetToKinamatic");
			StopCoroutine("DelayFreeRotation");
			base.rigidbody.freezeRotation = false;
			base.rigidbody.constraints = (RigidbodyConstraints)48;
			BoxCollider[] componentsInChildren = GetComponentsInChildren<BoxCollider>();
			BoxCollider[] array = componentsInChildren;
			foreach (BoxCollider obj in array)
			{
				Object.Destroy(obj);
			}
			StartCoroutine(TestBounds(2f));
		}
	}

	protected void OnTriggerEnter(Collider iCollision)
	{
		float sqrMagnitude = base.gameObject.rigidbody.velocity.sqrMagnitude;
		if (triggerOn && IsBeingDragged && iCollision.gameObject.tag == GHConst.TAG_BODY_PART && sqrMagnitude >= hitBossVelocitySquare)
		{
			GameObject gameObject = null;
			triggerOn = false;
			StartCoroutine(turnOnTrigger());
			gameObject = ((!GameModel.IsRatedR() || !(explosionPSRROnBossPrefab[base.weaponLevelInInt] != null)) ? explosionPSOnBossPrefab[base.weaponLevelInInt] : explosionPSRROnBossPrefab[base.weaponLevelInInt]);
			Vector3 position = theTransform.position;
			position.z -= 1f;
			if (gameObject != null)
			{
				PlayScene.instance.InstantiateManagedGO(gameObject, position, Quaternion.identity);
			}
			GHTool.PlaySound(explosionSounds, theTransform.position);
			AddForceAndTorque(explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			SendBossDamage(iCollision);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
		}
	}

	protected IEnumerator turnOnTrigger()
	{
		yield return new WaitForSeconds(triggerDelay[base.weaponLevelInInt]);
		triggerOn = true;
	}

	protected override void OnDragBegin()
	{
		base.rigidbody.isKinematic = false;
		IsBeingDragged = true;
		StartCoroutine(DelaySpin(delaySpinFor));
		StartCoroutine(TestBounds(1f));
		PlayScene.instance.whiteLightController.SetPositionBack();
		PlayScene.instance.whiteLightController.SetAlpha(0.7f, 1f, Color.black);
	}

	protected override void OnDragMoved()
	{
		if (!canSpin)
		{
			return;
		}
		if ((double)Mathf.Abs(newHammerAngVelZ) > (double)maxAngularVelocity * 0.75 && !GetComponent<AudioRepeatScript>().IsPlaying())
		{
			GetComponent<AudioRepeatScript>().StartLoop();
		}
		if (Mathf.Abs(newHammerAngVelZ) < maxAngularVelocity)
		{
			if (spinClockwise)
			{
				newHammerAngVelZ -= pickUpSpeed;
			}
			else
			{
				newHammerAngVelZ += pickUpSpeed;
			}
		}
		base.rigidbody.isKinematic = false;
		newHammerAngVel.z = newHammerAngVelZ;
		hammerTran.rigidbody.angularVelocity = newHammerAngVel;
	}

	protected override void OnDragEnd()
	{
		IsBeingDragged = false;
		GetComponent<AudioRepeatScript>().StopLoop();
		if (Mathf.Abs(newHammerAngVelZ) > maxAngularVelocity - pickUpSpeed)
		{
			base.rigidbody.velocity = Vector3.zero;
			base.rigidbody.AddForce((bossTran.position - hammerTran.position).normalized * deltaHomingForce, ForceMode.Force);
			Quaternion quaternion = Quaternion.LookRotation((bossTran.position - hammerTran.position).normalized, new Vector3(0f, 0f, -1f));
			quaternion.x = 0f;
			quaternion.y = 0f;
			GHTool.RotateTo(base.gameObject, quaternion.eulerAngles, 0f);
			base.rigidbody.freezeRotation = true;
			StartCoroutine("DelayFreeRotation", 0.5f);
			ishoming = true;
		}
		else
		{
			PlayScene.instance.whiteLightController.SetAlpha(0f, 1f, Color.black);
		}
		canSpin = false;
		newHammerAngVelZ = 0f;
		StartCoroutine("DelayHoming", 1.5f);
		StartCoroutine("TestBounds", 3f);
	}

	protected IEnumerator DelaySpin(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		if (base.rigidbody.angularVelocity.z > 0f)
		{
			spinClockwise = false;
		}
		else
		{
			spinClockwise = true;
		}
		newHammerAngVel = hammerTran.rigidbody.angularVelocity;
		canSpin = true;
	}

	protected IEnumerator DelayHoming(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		ishoming = false;
	}

	protected IEnumerator DelaySetToKinamatic(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		if (!dragScript.isBeingDragged && base.rigidbody != null)
		{
			base.rigidbody.isKinematic = true;
		}
	}

	protected IEnumerator TestBounds(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		if (PlayScene.instance.GetCurrentStageID() == StageID.Spaceship)
		{
			if (Mathf.Abs(hammerTran.position.x) > 2f || Mathf.Abs(hammerTran.position.y) > 2f)
			{
				PlayScene.instance.whiteLightController.SetAlpha(0f, 1f, Color.black);
				DestroyWeapon();
			}
		}
		else if (hammerTran.position.y < PlayScene.instance.getStageFloorY() - 0.5f)
		{
			PlayScene.instance.whiteLightController.SetAlpha(0f, 1f, Color.black);
			DestroyWeapon();
		}
	}

	protected IEnumerator DelayFreeRotation(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		base.rigidbody.freezeRotation = false;
		base.rigidbody.constraints = (RigidbodyConstraints)48;
		PlayScene.instance.whiteLightController.SetAlpha(0f, 1f, Color.black);
	}
}
