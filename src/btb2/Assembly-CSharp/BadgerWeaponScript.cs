using UnityEngine;

public class BadgerWeaponScript : PointTowardsBossActionMeleeWeapon
{
	public GameObject frontLeg;

	public GameObject frontLegRev;

	public GameObject frontLegColliderPrefab;

	public GameObject frontLegRevColliderPrefab;

	public float frontLegMinAngle = -10f;

	public float frontLegMaxAngle = 30f;

	public GameObject backLeg;

	public GameObject backLegRev;

	public GameObject backLegColliderPrefab;

	public GameObject backLegRevColliderPrefab;

	public float backLegMinAngle = -40f;

	public float backLegMaxAngle = 40f;

	private BadgerLegWeaponScript frontLegScript;

	private BadgerLegWeaponScript backLegScript;

	private BadgerLegWeaponScript frontLegRevScript;

	private BadgerLegWeaponScript backLegRevScript;

	public GameObject badgerPrefab;

	private tk2dSprite badgerSprite;

	private float frontMultiplier = 1f;

	private float backMultiplier = -2f;

	private float frontRot;

	private float backRot;

	private Vector3 frontRotVec;

	private Vector3 backRotVec;

	public float pickedUpMultiplier = 2f;

	private Vector3 axis = new Vector3(0f, 0f, 1f);

	private bool pickedUp;

	public int moveForce = 100;

	private int moveMultiplier = -1;

	protected override void Start()
	{
		base.Start();
		frontRot = 0f;
		backRot = 0f;
		frontRotVec = new Vector3(0f, 1f, 0f);
		backRotVec = new Vector3(0f, 1f, 0f);
		backRotVec = Quaternion.AngleAxis(15f, Vector3.up) * backRotVec;
		if (frontLeg != null)
		{
			frontLeg.transform.parent = badgerPrefab.transform;
		}
		if (backLeg != null)
		{
			backLeg.transform.parent = badgerPrefab.transform;
		}
		badgerSprite = badgerPrefab.GetComponent<tk2dSprite>();
		frontLegScript = frontLegColliderPrefab.GetComponent<BadgerLegWeaponScript>();
		frontLegRevScript = frontLegColliderPrefab.GetComponent<BadgerLegWeaponScript>();
		backLegScript = backLegColliderPrefab.GetComponent<BadgerLegWeaponScript>();
		backLegRevScript = backLegRevColliderPrefab.GetComponent<BadgerLegWeaponScript>();
	}

	protected override void Update()
	{
		base.Update();
		if (frontLeg != null)
		{
			frontRot += frontMultiplier * ((!IsBeingDragged) ? 1f : pickedUpMultiplier);
			frontRotVec = Quaternion.Euler(0f, 0f, frontRot) * Vector3.up;
			Quaternion localRotation = Quaternion.LookRotation(frontRotVec, new Vector3(0f, 0f, -1f));
			localRotation.x = 0f;
			localRotation.y = 0f;
			frontLeg.transform.localRotation = localRotation;
			frontLegRev.transform.localRotation = localRotation;
			if ((frontRot >= frontLegMaxAngle && frontMultiplier > 0f) || (frontRot <= frontLegMinAngle && frontMultiplier < 0f))
			{
				frontMultiplier *= -1f;
			}
		}
		if (backLeg != null)
		{
			backRot += backMultiplier * ((!IsBeingDragged) ? 1f : pickedUpMultiplier);
			backRotVec = Quaternion.Euler(0f, 0f, backRot) * Vector3.up;
			Quaternion localRotation2 = Quaternion.LookRotation(backRotVec, new Vector3(0f, 0f, -1f));
			localRotation2.x = 0f;
			localRotation2.y = 0f;
			backLeg.transform.localRotation = localRotation2;
			backLegRev.transform.localRotation = localRotation2;
			if ((backRot >= backLegMaxAngle && backMultiplier > 0f) || (backRot <= backLegMinAngle && backMultiplier < 0f))
			{
				backMultiplier *= -1f;
				badgerPrefab.rigidbody.AddForce(new Vector3(moveForce * moveMultiplier, 0f, 0f));
			}
		}
		if ((double)base.transform.position.x < -1.1 && moveMultiplier == -1)
		{
			moveMultiplier *= -1;
			Vector3 scale = badgerSprite.scale;
			scale.x = -1f;
			badgerSprite.scale = scale;
			frontLeg.active = false;
			frontLegRev.active = true;
			backLeg.active = false;
			backLegRev.active = true;
			if (IsBeingDragged)
			{
				frontLegRevScript.ResetCollision();
				backLegRevScript.ResetCollision();
				frontLegRevColliderPrefab.collider.enabled = true;
				backLegRevColliderPrefab.collider.enabled = true;
			}
		}
		else if ((double)base.transform.position.x > 1.1 && moveMultiplier == 1)
		{
			moveMultiplier *= -1;
			Vector3 scale2 = badgerSprite.scale;
			scale2.x = 1f;
			badgerSprite.scale = scale2;
			frontLeg.active = true;
			frontLegRev.active = false;
			backLeg.active = true;
			backLegRev.active = false;
			if (IsBeingDragged)
			{
				frontLegScript.ResetCollision();
				backLegScript.ResetCollision();
				frontLegColliderPrefab.collider.enabled = true;
				backLegColliderPrefab.collider.enabled = true;
			}
		}
		if (!IsBeingDragged)
		{
			Vector3 iPosition = new Vector3(0f, 1f, 0f);
			if ((double)Mathf.Abs(base.rigidbody.rotation.z) < 0.02)
			{
				GHTool.RotateTo(base.gameObject, iPosition, 0f);
			}
			else
			{
				GHTool.RotateTo(base.gameObject, iPosition, 0.5f);
			}
		}
	}

	public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
	}

	protected override void OnDragBegin()
	{
		base.OnDragBegin();
		frontLegScript.ResetCollision();
		frontLegRevScript.ResetCollision();
		backLegScript.ResetCollision();
		backLegRevScript.ResetCollision();
		frontLegColliderPrefab.collider.enabled = true;
		backLegColliderPrefab.collider.enabled = true;
		frontLegRevColliderPrefab.collider.enabled = true;
		backLegRevColliderPrefab.collider.enabled = true;
	}

	protected override void OnDragEnd()
	{
		base.OnDragEnd();
		frontLegColliderPrefab.collider.enabled = false;
		backLegColliderPrefab.collider.enabled = false;
		frontLegRevColliderPrefab.collider.enabled = false;
		backLegRevColliderPrefab.collider.enabled = false;
		backRot = (frontRot = 0f);
	}

	protected override void OnDragMoved()
	{
		GameObject gameObject = PlayScene.instance.GetBoss().head.gameObject;
		Vector3 forward = ((!aimForBody) ? gameObject.transform.position : (gameObject.transform.position - new Vector3(0f, 0.4f, 0f))) - base.transform.position;
		Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, 1f));
		rotation.x = 0f;
		rotation.y = 0f;
		if (!(forward.sqrMagnitude > minDistanceAwayToRotate) || !useRotationAction)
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
				base.transform.localScale = localScale;
				flipCoolDownTimer = flipCoolDownTime;
			}
		}
		else if (!onRight && flipCoolDownTimer <= 0f)
		{
			onRight = true;
			Vector3 localScale2 = base.transform.localScale;
			localScale2.x *= -1f;
			base.transform.localScale = localScale2;
			flipCoolDownTimer = flipCoolDownTime;
		}
	}
}
