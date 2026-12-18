using UnityEngine;

public class ScissorWeaponScript : SlashWeaponScript
{
	private double updateTime = 0.02;

	private double timestamp;

	public GameObject prefabWoundExplosion;

	public GameObject prefabHairExplosion;

	public GameObject bladeHinge1;

	public GameObject bladeHinge2;

	public GameObject blade1;

	public GameObject blade2;

	private int bladeAngle;

	private bool bladeDirection = true;

	private bool isSteelScissor;

	private bool firstCut = true;

	private Office MemoryOffice;

	public GameObject scissorPoint;

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		float num = Random.Range(1f, 10f);
		int num2 = 0;
		if (num < 1.5f)
		{
			isSteelScissor = true;
			tk2dSprite component = blade1.GetComponent<tk2dSprite>();
			if (component != null)
			{
				num2 = component.GetSpriteIdByName("scissorsb1");
			}
			if (num2 != 0)
			{
				component.spriteId = num2;
			}
			component = blade2.GetComponent<tk2dSprite>();
			if (component != null)
			{
				num2 = component.GetSpriteIdByName("scissorsb2");
			}
			if (num2 != 0)
			{
				component.spriteId = num2;
			}
			return;
		}
		Office lastUsedOffice = GameController.instance.saveFile.lastUsedOffice;
		if (lastUsedOffice == Office.AmberModern)
		{
			tk2dSprite component2 = blade1.GetComponent<tk2dSprite>();
			if (component2 != null)
			{
				num2 = component2.GetSpriteIdByName("scissorsc1");
			}
			if (num2 != 0)
			{
				component2.spriteId = num2;
			}
			component2 = blade2.GetComponent<tk2dSprite>();
			if (component2 != null)
			{
				num2 = component2.GetSpriteIdByName("scissorsc2");
			}
			if (num2 != 0)
			{
				component2.spriteId = num2;
			}
		}
		MemoryOffice = lastUsedOffice;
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
		if (bladeDirection)
		{
			if (bladeAngle < 30)
			{
				bladeAngle += 5;
				bladeHinge1.transform.Rotate(0f, 0f, 5f, Space.Self);
				bladeHinge2.transform.Rotate(0f, 0f, -5f, Space.Self);
			}
			else
			{
				bladeDirection = false;
			}
		}
		else if (bladeAngle > 0)
		{
			bladeAngle -= 5;
			bladeHinge1.transform.Rotate(0f, 0f, -5f, Space.Self);
			bladeHinge2.transform.Rotate(0f, 0f, 5f, Space.Self);
		}
		else
		{
			bladeDirection = true;
		}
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
					DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, scissorPoint.transform.position);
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
						DoShaveExplosion(scissorPoint.transform.position, prefabWoundExplosion);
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
						DoShaveExplosion(scissorPoint.transform.position, prefabWoundExplosion);
					}
					else if (gameObject.name == "head" && base.transform.position.y > gameObject.transform.position.y)
					{
						if (isSteelScissor && firstCut)
						{
							MessageCreateCoins messageCreateCoins = new MessageCreateCoins(10f);
							firstCut = false;
						}
						BodyPartHead component = gameObject.GetComponent<BodyPartHead>();
						if (component.ScissorSetHairStyle())
						{
							DoShaveExplosion(scissorPoint.transform.position, prefabHairExplosion);
						}
						else
						{
							DoShaveExplosion(scissorPoint.transform.position, prefabWoundExplosion);
						}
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

	public virtual void DoShaveExplosion(Vector3 iPosition, GameObject iExplosionPrefab)
	{
		Vector3 iPosition2 = iPosition;
		if (destroyAnimationInFrontOfBoss)
		{
			iPosition2.z = -0.7f;
		}
		if (prefabHairExplosion != null)
		{
			GameController.instance.InstantiatePS(iExplosionPrefab, iPosition2, Quaternion.identity);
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
			if (!isSteelScissor)
			{
				Office lastUsedOffice = GameController.instance.saveFile.lastUsedOffice;
				if (false || MemoryOffice != lastUsedOffice)
				{
					int num = 0;
					if (lastUsedOffice == Office.AmberModern)
					{
						tk2dSprite component = blade1.GetComponent<tk2dSprite>();
						if (component != null)
						{
							num = component.GetSpriteIdByName("scissorsc1");
						}
						if (num != 0)
						{
							component.spriteId = num;
						}
						component = blade2.GetComponent<tk2dSprite>();
						if (component != null)
						{
							num = component.GetSpriteIdByName("scissorsc2");
						}
						if (num != 0)
						{
							component.spriteId = num;
						}
					}
					else
					{
						tk2dSprite component2 = blade1.GetComponent<tk2dSprite>();
						if (component2 != null)
						{
							num = component2.GetSpriteIdByName("scissors1");
						}
						if (num != 0)
						{
							component2.spriteId = num;
						}
						component2 = blade2.GetComponent<tk2dSprite>();
						if (component2 != null)
						{
							num = component2.GetSpriteIdByName("scissors2");
						}
						if (num != 0)
						{
							component2.spriteId = num;
						}
					}
					MemoryOffice = lastUsedOffice;
				}
			}
		}
		if (iTouchType == TouchType.OnMoved)
		{
			GetComponent<AudioRepeat>().isEnabled = true;
			if (!isSteelScissor)
			{
				Office lastUsedOffice2 = GameController.instance.saveFile.lastUsedOffice;
				if (false || MemoryOffice != lastUsedOffice2)
				{
					int num2 = 0;
					if (lastUsedOffice2 == Office.AmberModern)
					{
						tk2dSprite component3 = blade1.GetComponent<tk2dSprite>();
						if (component3 != null)
						{
							num2 = component3.GetSpriteIdByName("scissorsc1");
						}
						if (num2 != 0)
						{
							component3.spriteId = num2;
						}
						component3 = blade2.GetComponent<tk2dSprite>();
						if (component3 != null)
						{
							num2 = component3.GetSpriteIdByName("scissorsc2");
						}
						if (num2 != 0)
						{
							component3.spriteId = num2;
						}
					}
					else
					{
						tk2dSprite component4 = blade1.GetComponent<tk2dSprite>();
						if (component4 != null)
						{
							num2 = component4.GetSpriteIdByName("scissors1");
						}
						if (num2 != 0)
						{
							component4.spriteId = num2;
						}
						component4 = blade2.GetComponent<tk2dSprite>();
						if (component4 != null)
						{
							num2 = component4.GetSpriteIdByName("scissors2");
						}
						if (num2 != 0)
						{
							component4.spriteId = num2;
						}
					}
					MemoryOffice = lastUsedOffice2;
				}
			}
		}
		if (iTouchType == TouchType.OnEnded)
		{
			GetComponent<AudioRepeat>().isEnabled = false;
		}
	}
}
