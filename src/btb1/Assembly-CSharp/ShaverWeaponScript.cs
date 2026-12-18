using UnityEngine;

public class ShaverWeaponScript : SlashWeaponScript
{
	private double updateTime = 0.02;

	private double timestamp;

	public GameObject prefabWoundExplosion;

	public GameObject prefabHairExplosion;

	public GameObject shaverPoint;

	public GameObject shaverbody;

	private Office memoryOffice;

	private bool initializeFlag;

	protected override void Awake()
	{
		base.Awake();
		if (shaverPoint == null)
		{
			shaverPoint = GameObject.Find("shaverPoint");
		}
	}

	protected override void Start()
	{
		base.Start();
		Office lastUsedOffice = GameController.instance.saveFile.lastUsedOffice;
		if (memoryOffice != lastUsedOffice)
		{
			if (lastUsedOffice == Office.AmberModern)
			{
				ChangeShaverSprite("razorbody");
				initializeFlag = true;
			}
			else
			{
				ChangeShaverSprite("shaver");
				initializeFlag = true;
			}
		}
		memoryOffice = lastUsedOffice;
	}

	protected override void Update()
	{
		base.Update();
		if ((double)Time.fixedTime - timestamp > updateTime)
		{
			timestamp = Time.time;
			Vector3 forward = GameController.instance.currentBossRef.head.transform.position - base.transform.position;
			Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			base.transform.rotation = rotation;
		}
		if (initializeFlag)
		{
			return;
		}
		Office lastUsedOffice = GameController.instance.saveFile.lastUsedOffice;
		if (memoryOffice != lastUsedOffice)
		{
			if (lastUsedOffice == Office.AmberModern)
			{
				ChangeShaverSprite("razorbody");
			}
			else
			{
				ChangeShaverSprite("shaver");
			}
		}
		else
		{
			ChangeShaverSprite("shaver");
		}
		memoryOffice = lastUsedOffice;
		initializeFlag = true;
	}

	public override void DragEndedOnMenuButton()
	{
		base.DragEndedOnMenuButton();
		GetComponent<AudioRepeat>().isEnabled = false;
	}

	protected override void OnTriggerEnter(Collider icollider)
	{
		if (isSlashing && (explosionCount < maximumExplosionTimes || maximumExplosionTimes == -1) && explosionCoolDownTimer <= 0f)
		{
			GameObject gameObject = icollider.gameObject;
			explosionCoolDownTimer = explosionCoolDown;
			if (gameObject.tag == "BodyPart" || !canOnlySlashBoss)
			{
				Vector3 velocity = icollider.rigidbody.velocity;
				if (velocity.y <= launchSpeed)
				{
					velocity.y = launchSpeed;
				}
				else
				{
					velocity.y += launchSpeed;
				}
				if (!gameObject.rigidbody.isKinematic)
				{
					gameObject.rigidbody.velocity = velocity;
				}
				if (GetCurrentExplosionPrefab() != null)
				{
					DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, shaverPoint.transform.position);
				}
				if (gameObject.tag == "BodyPart")
				{
					GHUtility.PlaySound(collideBossSounds, base.transform.position);
					SendBossDamage(icollider);
					if (gameObject.name == "body")
					{
						if (!gameObject.rigidbody.isKinematic)
						{
							gameObject.rigidbody.velocity = velocity * 2f;
						}
					}
					else
					{
						GameObject gameObject2 = GameController.instance.currentBossRef.body.gameObject;
						if (!gameObject2.rigidbody.isKinematic)
						{
							gameObject2.rigidbody.velocity = velocity;
						}
					}
					if (gameObject.name == "head" && base.transform.position.y < gameObject.transform.position.y)
					{
						DoShaveHeadBloodExplosion(shaverPoint.transform.position);
					}
					else if (gameObject.name == "head" && base.transform.position.y > gameObject.transform.position.y)
					{
						DoShaveHeadExplosion(shaverPoint.transform.position);
						BodyPartHead component = gameObject.GetComponent<BodyPartHead>();
						float num = Random.Range(1f, 10f);
						component.ShaverSetHairStyle(currentLevel);
					}
					if (showBrightLight)
					{
						foregroundController.ShowBrightLight(0.8f, 0.001f, 0.01f, 0.001f);
					}
				}
			}
		}
		icollider.enabled = false;
		icollider.enabled = true;
	}

	public virtual void DoShaveHeadBloodExplosion(Vector3 iPosition)
	{
		Vector3 iPosition2 = iPosition;
		if (destroyAnimationInFrontOfBoss)
		{
			iPosition2.z = -0.7f;
		}
		if (prefabHairExplosion != null)
		{
			GameController.instance.InstantiatePS(prefabWoundExplosion, iPosition2, Quaternion.identity);
		}
		GHUtility.PlaySound(explosionSounds, iPosition);
		AddWallRemains(iPosition);
	}

	public virtual void DoShaveHeadExplosion(Vector3 iPosition)
	{
		Vector3 iPosition2 = iPosition;
		if (destroyAnimationInFrontOfBoss)
		{
			iPosition2.z = -0.7f;
		}
		if (prefabHairExplosion != null)
		{
			GameController.instance.InstantiatePS(prefabHairExplosion, iPosition2, Quaternion.identity);
		}
		GHUtility.PlaySound(explosionSounds, iPosition);
		AddWallRemains(iPosition);
	}

	public override void WeaponAction(Vector3 iTouchEndedPosition, TouchType iTouchType)
	{
		base.WeaponAction(iTouchEndedPosition, iTouchType);
		if (iTouchType == TouchType.OnBegan)
		{
			GetComponent<AudioRepeat>().isEnabled = true;
			Office lastUsedOffice = GameController.instance.saveFile.lastUsedOffice;
			if (lastUsedOffice == Office.AmberModern)
			{
				ChangeShaverSprite("razorbody");
			}
			else
			{
				ChangeShaverSprite("shaver");
			}
			memoryOffice = lastUsedOffice;
		}
		if (iTouchType == TouchType.OnMoved)
		{
			GetComponent<AudioRepeat>().isEnabled = true;
			Office lastUsedOffice2 = GameController.instance.saveFile.lastUsedOffice;
			if (memoryOffice != lastUsedOffice2)
			{
				if (lastUsedOffice2 == Office.AmberModern)
				{
					ChangeShaverSprite("razorbody");
				}
				else
				{
					ChangeShaverSprite("shaver");
				}
			}
		}
		if (iTouchType == TouchType.OnEnded)
		{
			GetComponent<AudioRepeat>().isEnabled = false;
		}
	}

	public void ChangeShaverSprite(string iSpriteName)
	{
		if (!(shaverbody != null))
		{
			return;
		}
		tk2dSprite component = shaverbody.GetComponent<tk2dSprite>();
		if (component != null)
		{
			int spriteIdByName = component.GetSpriteIdByName(iSpriteName);
			if (spriteIdByName != 0)
			{
				component.spriteId = spriteIdByName;
			}
		}
	}
}
