using UnityEngine;

public class FoamFingerWeaponScript : SlashWeaponScript
{
	public Color[] randomColours = new Color[2]
	{
		Color.red,
		Color.blue
	};

	public bool coloursRestrictedByLevel = true;

	public tk2dSprite baseSprite;

	public float swingTime = 1f;

	public float swingAngle = 75f;

	protected float swingTimer = -1f;

	protected bool swingingRight;

	public bool randomImageRestrictedByLevel = true;

	public float chanceMiddleFinger = 0.1f;

	public float chanceMiddleFingerRR = 0.3f;

	public float chancePinkyFinger = 0.1f;

	public float[] chanceToMakePuke = new float[2] { 0.01f, 0.03f };

	protected override void Start()
	{
		base.Start();
		baseSprite.color = randomColours[Random.Range(0, (int)(((!coloursRestrictedByLevel) ? 1f : ((base.weaponLevelInInt <= 0) ? 1f : 0.5f)) * (float)randomColours.Length))];
	}

	protected override void Update()
	{
		base.Update();
		if (swingingRight)
		{
			swingTimer += Time.deltaTime;
			if (swingTimer >= swingTime)
			{
				swingingRight = false;
				swingTimer = swingTime;
				if (GetExplosionPrefabOnWall() != null)
				{
					PlayScene.instance.InstantiateManagedGO(GetExplosionPrefabOnWall(), base.transform.position, base.transform.rotation);
				}
			}
			float num = swingTimer / swingTime * swingAngle;
			base.transform.RotateAround(base.transform.position + base.transform.rotation * (Vector3.down * dragOffset.y), Vector3.forward, num - base.transform.rotation.eulerAngles.z);
			return;
		}
		swingTimer -= Time.deltaTime;
		if (swingTimer <= 0f - swingTime)
		{
			swingingRight = true;
			swingTimer = 0f - swingTime;
			if (GetExplosionPrefabOnWall() != null)
			{
				PlayScene.instance.InstantiateManagedGO(GetExplosionPrefabOnWall(), base.transform.position, base.transform.rotation);
			}
		}
		float num2 = swingTimer / swingTime * swingAngle;
		base.transform.RotateAround(base.transform.position + base.transform.rotation * (Vector3.down * dragOffset.y), Vector3.forward, num2 - base.transform.rotation.eulerAngles.z);
	}

	public override void DoSlash(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos)
	{
		Vector3 to = iEndedPos;
		to.z = -0.54f;
		Vector3 vector = new Vector3(dragOffset.x, dragOffset.y, 0f);
		to += base.transform.rotation * dragOffset;
		base.gameObject.transform.position = Vector3.Lerp(base.gameObject.transform.position, to, 0.5f);
	}

	protected override void OnTriggerEnter(Collider icollider)
	{
		if (isSlashing && explosionCoolDownTimer <= 0f && icollider.gameObject.tag == GHConst.TAG_BODY_PART && Random.value <= chanceToMakePuke[base.weaponLevelInInt])
		{
			PlayScene.instance.GetCurrentBoss().PlayPukingAction();
			explosionCoolDownTimer = explosionCoolDown;
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective43).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective43);
			}
		}
		base.OnTriggerEnter(icollider);
	}

	public void changeColour()
	{
		baseSprite.color = randomColours[Random.Range(0, (int)(((!coloursRestrictedByLevel) ? 1f : ((base.weaponLevelInInt <= 0) ? 0.5f : 1f)) * (float)randomColours.Length))];
		if (GameModel.IsRatedR() && Random.value < chanceMiddleFingerRR)
		{
			base.gameObject.GetComponent<tk2dSprite>().spriteId = base.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("FoamFinger11");
			baseSprite.spriteId = baseSprite.GetSpriteIdByName("FoamFinger10");
		}
		else if (!randomImageRestrictedByLevel || base.weaponLevelInInt > 0)
		{
			if (Random.value < chanceMiddleFinger)
			{
				base.gameObject.GetComponent<tk2dSprite>().spriteId = base.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("FoamFinger11");
				baseSprite.spriteId = baseSprite.GetSpriteIdByName("FoamFinger10");
			}
			else if (Random.value < chancePinkyFinger)
			{
				base.gameObject.GetComponent<tk2dSprite>().spriteId = base.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("FoamFinger21");
				baseSprite.spriteId = baseSprite.GetSpriteIdByName("FoamFinger20");
			}
			else
			{
				base.gameObject.GetComponent<tk2dSprite>().spriteId = base.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("FoamFinger01");
				baseSprite.spriteId = baseSprite.GetSpriteIdByName("FoamFinger00");
			}
		}
		else
		{
			base.gameObject.GetComponent<tk2dSprite>().spriteId = base.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("FoamFinger01");
			baseSprite.spriteId = baseSprite.GetSpriteIdByName("FoamFinger00");
		}
	}
}
