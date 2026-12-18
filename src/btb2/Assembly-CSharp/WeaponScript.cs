using System.Collections;
using UnityEngine;

public class WeaponScript : MonoBehaviour
{
	public delegate void DestroyWeaponDelegate(WeaponScript iWeaponScript);

	public WeaponID weaponID = WeaponID.None;

	public float[] damage = new float[2] { 1f, 1f };

	public float[] coinsPerHit = new float[2] { 1f, 1.5f };

	public WoundID woundID;

	public bool weaponInFrontOfBoss = true;

	public bool explosionPSInFrontOfBoss = true;

	public GameObject[] explosionPSOnBossPrefab = new GameObject[2];

	public GameObject[] explosionPSOnWallPrefab = new GameObject[2];

	public GameObject[] explosionPSRROnBossPrefab = new GameObject[2];

	public GameObject[] explosionPSRROnWallPrefab = new GameObject[2];

	public float explosionTorque;

	public float explosionForce;

	public float explosionRadius = 2f;

	public float explosionUpwardMult = 1f;

	public bool doWallExplosionOnOthers;

	public AudioClip[] creationSounds;

	public AudioClip[] collideWallSounds;

	public AudioClip[] collideBossSounds;

	public AudioClip[] explosionSounds;

	public float soundVolume = 1f;

	public bool canHaveRemains;

	public GameObject[] remainPrefabs;

	public bool canDetonateOtherObject;

	public float destroyTime = 30f;

	public GameObject destroyPSPrefab;

	public bool destroyFadeOut;

	public float destroyFadeOutTime;

	public bool alternateImageRestrictedByLevel = true;

	public string[] alternateImageNames;

	public float[] alternateImagePercentage;

	public float[] alternateImageCriticalMultiplier;

	protected int alternateImageIndex = -1;

	protected bool hasCollided;

	protected Transform theTransform;

	public DestroyWeaponDelegate destroyWeaponDelegate;

	protected bool isDestroied;

	public int weaponLevelInInt { get; protected set; }

	protected virtual void Awake()
	{
		theTransform = base.transform;
	}

	protected virtual void Start()
	{
		if ((GameModel.instance.serverVars.isInReview || GameModel.instance.BelowLevelToHaveBlood()) && (woundID == WoundID.Cut || woundID == WoundID.Bruise || woundID == WoundID.Swollen || woundID == WoundID.Burn))
		{
			woundID = WoundID.None;
		}
		StartCoroutine("AutoDestoryGameObject");
		GHTool.PlaySound(creationSounds, base.transform.position);
		if (PlayScene.instance.GetCurrentStageID() == StageID.Spaceship)
		{
			explosionUpwardMult = 0f;
		}
	}

	protected virtual void Update()
	{
	}

	public virtual void InitWeaponScript(GameObject iTouchedGO, Vector3 iWeaponPosition, WeaponLevel iWeaponLevel)
	{
		InitWeaponScript(iWeaponPosition, (int)iWeaponLevel);
	}

	public virtual void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
	{
		Vector3 position = iWeaponPosition;
		if (weaponInFrontOfBoss)
		{
			position.z = -0.54f;
		}
		else
		{
			position.z = -0.48f;
		}
		theTransform.position = position;
		weaponLevelInInt = 0;
		if (iWeaponLevel == 1)
		{
			weaponLevelInInt = 1;
		}
		SetAlternateImage();
	}

	public virtual void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
	}

	protected virtual void OnCollisionEnter(Collision iCollision)
	{
		if (!hasCollided)
		{
			GameObject gameObject = null;
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				gameObject = GetExplosionPrefabOnBoss();
				GHTool.PlaySound(collideBossSounds, iCollision.transform.position);
				if (weaponID == WeaponID.BB && Random.value > 0.8f)
				{
					SendBossDamage(iCollision, iCanSetExpression: false);
					if (!PlayScene.instance.GetBoss().IsBossDead())
					{
						PlayScene.instance.GetBoss().SetBossExpressionWithSound(BossExpression.Laugh, BossSound.ShortLaugh1);
					}
				}
				else
				{
					SendBossDamage(iCollision);
				}
			}
			else if (iCollision.gameObject.tag == GHConst.TAG_WALL || doWallExplosionOnOthers)
			{
				gameObject = GetExplosionPrefabOnWall();
				GHTool.PlaySound(collideWallSounds, iCollision.transform.position, soundVolume);
			}
			else
			{
				gameObject = GetExplosionPrefabOnWall();
				GHTool.PlaySound(collideWallSounds, iCollision.transform.position, soundVolume);
			}
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			if (remainPrefabs.Length > 0)
			{
				CreateRemains(iCollision.gameObject, iCollision.transform.position, remainPrefabs[0]);
			}
		}
		hasCollided = true;
	}

	protected virtual GameObject CreateRemains(GameObject iCollidedGO, Vector3 iCollidedPos, GameObject iRemainPrefab)
	{
		GameObject gameObject = null;
		GameObject gameObject2 = null;
		Vector3 vector = iCollidedPos;
		bool flag = false;
		if (iRemainPrefab == null)
		{
			return null;
		}
		if (iCollidedGO != null)
		{
			WeaponScript component = iCollidedGO.GetComponent<WeaponScript>();
			BodyPart component2 = iCollidedGO.GetComponent<BodyPart>();
			StageObjectScript component3 = iCollidedGO.GetComponent<StageObjectScript>();
			if (component2 != null)
			{
				vector.z = -0.512f;
				flag = true;
			}
			else if (component3 != null && component3.canHaveRemains)
			{
				flag = true;
			}
			else if (component != null && component.canHaveRemains)
			{
				flag = true;
			}
			if (flag && gameObject2 == null)
			{
				gameObject = PlayScene.instance.InstantiateManagedGO(iRemainPrefab, vector, Quaternion.identity);
				gameObject2 = iCollidedGO;
			}
		}
		else
		{
			vector.z = 1f;
			Collider[] array = Physics.OverlapSphere(vector, 0.01f);
			for (int i = 0; i < array.Length; i++)
			{
				GameObject gameObject3 = array[i].gameObject;
				if (gameObject3.layer == 16)
				{
					gameObject2 = gameObject3;
					gameObject = PlayScene.instance.InstantiateManagedGO(iRemainPrefab, vector, Quaternion.identity);
					break;
				}
			}
		}
		if (gameObject != null && gameObject2 != null)
		{
			gameObject.transform.parent = gameObject2.transform;
		}
		return gameObject;
	}

	public virtual void DoExplosion(Vector3 iPosition)
	{
		GameObject gameObject = null;
		gameObject = GetExplosionPrefabOnWall();
		if (gameObject == null)
		{
			gameObject = destroyPSPrefab;
		}
		if (gameObject == null)
		{
			gameObject = GetExplosionPrefabOnBoss();
		}
		DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iPosition);
	}

	protected virtual void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		if ((GameModel.instance.serverVars.isInReview || GameModel.instance.BelowLevelToHaveBlood()) && iExplosionPrefab != null)
		{
			string text = iExplosionPrefab.name;
			if (text != null && text.ToLower().Contains("blood"))
			{
				iExplosionPrefab = ((explosionPSOnWallPrefab.Length <= 0) ? null : explosionPSOnWallPrefab[0]);
			}
		}
		Vector3 iPosition2 = iPosition;
		if (explosionPSInFrontOfBoss)
		{
			iPosition2.z = -0.7f;
		}
		if (iExplosionPrefab != null)
		{
			PlayScene.instance.InstantiateManagedGO(iExplosionPrefab, iPosition2, Quaternion.identity);
		}
		GHTool.PlaySound(explosionSounds, iPosition, soundVolume);
		AddForceAndTorque(iForce, iTorque, iRadius, iUpwardMult, iPosition);
	}

	protected void AddForceAndTorque(float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		if (!(iForce > 0.1f) && !(iTorque > 0.1f))
		{
			return;
		}
		Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if (!(collider == null))
			{
				if (canDetonateOtherObject)
				{
					DetonateObject(collider.gameObject);
				}
				if (collider.rigidbody != null)
				{
					collider.rigidbody.AddTorque(0f, 0f, iTorque);
					collider.rigidbody.AddExplosionForce(iForce, iPosition, iRadius, iUpwardMult);
				}
			}
		}
	}

	protected GameObject GetExplosionPrefabOnBoss()
	{
		GameObject result = null;
		if (GameModel.IsRatedR() && weaponLevelInInt < explosionPSRROnBossPrefab.Length && explosionPSRROnBossPrefab[weaponLevelInInt] != null)
		{
			result = explosionPSRROnBossPrefab[weaponLevelInInt];
		}
		else if (weaponLevelInInt < explosionPSOnBossPrefab.Length)
		{
			result = explosionPSOnBossPrefab[weaponLevelInInt];
		}
		return result;
	}

	protected GameObject GetExplosionPrefabOnWall()
	{
		GameObject result = null;
		if (GameModel.IsRatedR() && weaponLevelInInt < explosionPSRROnWallPrefab.Length && explosionPSRROnWallPrefab[weaponLevelInInt] != null)
		{
			result = explosionPSRROnWallPrefab[weaponLevelInInt];
		}
		else if (weaponLevelInInt < explosionPSOnWallPrefab.Length)
		{
			result = explosionPSOnWallPrefab[weaponLevelInInt];
		}
		return result;
	}

	protected void SendBossMeleeDamage(Collision iCollision, bool iIsBeingDragged)
	{
		SendBossMeleeDamage(iCollision, iIsBeingDragged, iCanSetExpression: true);
	}

	protected void SendBossMeleeDamage(Collision iCollision, bool iIsBeingDragged, bool iCanSetExpression)
	{
		float num = 0.1f;
		BodyPart component = iCollision.gameObject.GetComponent<BodyPart>();
		if (component != null)
		{
			if (iIsBeingDragged)
			{
				SendBossDamage(iCollision, iCanSetExpression);
			}
			else
			{
				SendBossDamage(iCollision, num, num);
			}
			SendBossDamage(component, iCanSetExpression);
		}
	}

	protected void SendBossDamage(Collision iCollision)
	{
		SendBossDamage(iCollision, iCanSetExpression: true);
	}

	protected void SendBossDamage(Collision iCollision, bool iCanSetExpression)
	{
		BodyPart component = iCollision.gameObject.GetComponent<BodyPart>();
		if (component != null)
		{
			SendBossDamage(component, iCanSetExpression);
		}
	}

	protected void SendBossDamage(Collider iCollider)
	{
		SendBossDamage(iCollider, iCanSetExpression: true);
	}

	protected void SendBossDamage(Collider iCollider, bool iCanSetExpression)
	{
		BodyPart component = iCollider.gameObject.GetComponent<BodyPart>();
		if (component != null)
		{
			SendBossDamage(component, iCanSetExpression);
		}
	}

	protected virtual void SendBossDamage(BodyPart iBodyPart)
	{
		SendBossDamage(iBodyPart, iCanSetExpression: true);
	}

	protected virtual void SendBossDamage(BodyPart iBodyPart, bool iCanSetExpression)
	{
		if (iBodyPart != null && iBodyPart.bossScript != null)
		{
			float num = damage[weaponLevelInInt];
			if (alternateImageIndex > -1 && alternateImageIndex < alternateImageCriticalMultiplier.Length && alternateImageCriticalMultiplier[alternateImageIndex] > 0f)
			{
				num *= alternateImageCriticalMultiplier[alternateImageIndex];
			}
			float iDropCoinsOnGround = 0f;
			if (Random.value < num / 200f)
			{
				iDropCoinsOnGround = Random.Range(2f, 10f);
			}
			iBodyPart.bossScript.AttackBoss(num, coinsPerHit[weaponLevelInInt], woundID, weaponID, iBodyPart, iDropCoinsOnGround, iCanSetExpression);
		}
	}

	protected virtual void SendBossDamage(Collision iCollision, float iCoinMultiplier, float iDamageMultiplier)
	{
		SendBossDamage(iCollision, iCoinMultiplier, iDamageMultiplier, iCanSetExpression: true);
	}

	protected virtual void SendBossDamage(Collision iCollision, float iCoinMultiplier, float iDamageMultiplier, bool iCanSetExpression)
	{
		BodyPart component = iCollision.gameObject.GetComponent<BodyPart>();
		if (component != null && component.bossScript != null)
		{
			float iDamageAmount = damage[weaponLevelInInt] * iDamageMultiplier;
			float iCoinPerHit = coinsPerHit[weaponLevelInInt] * iCoinMultiplier;
			component.bossScript.AttackBoss(iDamageAmount, iCoinPerHit, woundID, weaponID, component);
		}
	}

	protected virtual void FlattenBoss(Collider iCollider, float iTime)
	{
		BodyPart component = iCollider.gameObject.GetComponent<BodyPart>();
		if (component != null)
		{
			SendBossFlatten(component, iTime);
		}
	}

	protected virtual void FlattenBoss(Collision iCollision, float iTime)
	{
		BodyPart component = iCollision.gameObject.GetComponent<BodyPart>();
		if (component != null)
		{
			SendBossFlatten(component, iTime);
		}
	}

	protected virtual void SendBossFlatten(BodyPart iBodyPart, float iTime)
	{
		iBodyPart.bossScript.FlattenBoss(iTime);
	}

	protected virtual void SetAlternateImage()
	{
		float num = Random.value;
		int num2 = alternateImagePercentage.Length;
		int num3 = 1;
		if (alternateImageRestrictedByLevel && weaponLevelInInt < num3 && num2 > weaponLevelInInt)
		{
			num2 = weaponLevelInInt;
		}
		for (int i = 0; i < num2; i++)
		{
			if (num > alternateImagePercentage[i])
			{
				num -= alternateImagePercentage[i];
				continue;
			}
			tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
			if (component != null && i < alternateImageNames.Length && alternateImageNames[i] != null && alternateImageNames[i].Trim() != string.Empty)
			{
				int spriteIdByName = component.GetSpriteIdByName(alternateImageNames[i]);
				if (spriteIdByName > 0)
				{
					component.spriteId = spriteIdByName;
					base.gameObject.name = base.gameObject.name + "_" + alternateImageNames[i];
					alternateImageIndex = i;
				}
			}
			break;
		}
	}

	protected void DetonateObject(GameObject iGO)
	{
		DetonatableObjectScript component = iGO.GetComponent<DetonatableObjectScript>();
		if (component != null)
		{
			component.DetonateNow();
		}
	}

	public virtual void DestroyWeapon()
	{
		if (!isDestroied)
		{
			isDestroied = true;
			Object.Destroy(base.gameObject);
			if (destroyPSPrefab != null)
			{
				PlayScene.instance.InstantiateManagedGO(destroyPSPrefab, base.gameObject.transform.position, Quaternion.identity);
			}
		}
	}

	protected virtual void OnDestroy()
	{
		if (destroyWeaponDelegate != null)
		{
			destroyWeaponDelegate(this);
		}
	}

	protected IEnumerator AutoDestoryGameObject()
	{
		if (destroyTime > 0f)
		{
			yield return new WaitForSeconds(destroyTime);
			if (destroyFadeOut)
			{
				yield return new WaitForSeconds(destroyFadeOutTime + 0.001f);
			}
			DestroyWeapon();
		}
	}

	public void ResetDestroyTimer(float newDestroyTime)
	{
		destroyTime = newDestroyTime;
		StopCoroutine("AutoDestoryGameObject");
		StartCoroutine("AutoDestoryGameObject");
	}

	public void ResetDestroyTimer()
	{
		StopCoroutine("AutoDestoryGameObject");
		StartCoroutine("AutoDestoryGameObject");
	}
}
