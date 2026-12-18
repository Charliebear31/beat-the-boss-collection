using UnityEngine;

public class ArabianKnifeWeaponScript : SwordActionMeleeWeaponScript
{
	public float offsetAngle = 270f;

	public GameObject hitObject;

	protected float hitDelay = 0.3f;

	protected float hitTimer;

	protected BossScript boss;

	protected bool weaponActive;

	public GameObject[] wallBlood;

	protected float cameraDist;

	protected Transform cameraT;

	protected float cameraAspect = 1f;

	protected float timesStabbed;

	protected float stabsPerLevel = 30f;

	protected float bloodLevel;

	public ParticleSystem BloodPS;

	protected float emissionRate;

	protected float maxLevel = 5f;

	protected override void Start()
	{
		base.Start();
		cameraT = PlayScene.instance.mainCamera.transform;
		cameraAspect = PlayScene.instance.mainCamera.aspect;
		cameraDist = PlayScene.instance.mainCamera.nearClipPlane;
		boss = PlayScene.instance.GetBoss();
		hitTimer = hitDelay;
		if (GameModel.instance.serverVars.isInReview || GameModel.instance.BelowLevelToHaveBlood())
		{
			BloodPS = null;
		}
		if (BloodPS != null)
		{
			emissionRate = BloodPS.emissionRate;
		}
	}

	protected override void Update()
	{
		base.Update();
		if (hitTimer > 0f)
		{
			hitTimer -= Time.deltaTime;
		}
		if (weaponActive && bloodLevel > 0f && hitObject != null && hitTimer <= 0f)
		{
			Object.Instantiate(hitObject, theTransform.position, Quaternion.identity);
			hitTimer = hitDelay;
		}
		if (BloodPS != null)
		{
			BloodPS.emissionRate = emissionRate * (bloodLevel / maxLevel);
		}
	}

	protected override void OnDragMoved()
	{
		Quaternion identity = Quaternion.identity;
		if (boss != null)
		{
			identity = Quaternion.LookRotation(base.transform.localPosition - boss.head.transform.position, new Vector3(0f, 0f, 1f));
			identity.x = 0f;
			identity.y = 0f;
			base.gameObject.transform.rotation = identity;
			base.transform.Rotate(0f, 0f, offsetAngle);
		}
	}

	protected override void OnDragBegin()
	{
		base.OnDragBegin();
		if (BloodPS != null)
		{
			BloodPS.enableEmission = true;
		}
		weaponActive = true;
	}

	protected override void OnDragEnd()
	{
		base.OnDragEnd();
		if (BloodPS != null)
		{
			BloodPS.enableEmission = false;
		}
		weaponActive = false;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		float sqrMagnitude = base.gameObject.rigidbody.velocity.sqrMagnitude;
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && sqrMagnitude >= 5f)
		{
			timesStabbed += 1f;
			if (bloodLevel < maxLevel && timesStabbed % stabsPerLevel == 0f)
			{
				bloodLevel += 1f;
			}
			if (!GameModel.instance.serverVars.isInReview && !GameModel.instance.BelowLevelToHaveBlood() && GameModel.IsRatedR())
			{
				PlayScene.instance.mainCameraScript.AddScreenBlood();
			}
		}
	}
}
