using System;
using System.Collections;
using UnityEngine;

public class WeaponScript : MonoBehaviour
{
	public delegate void DestroyWeaponDelegate(WeaponScript iWeaponScript);

	public WeaponID weaponID;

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

	public bool canHaveRemains;

	public GameObject[] remainPrefabs;

	public bool canDetonateOtherObject;

	public float destroyTime = 30f;

	public GameObject destroyPSPrefab;

	public bool destroyFadeOut;

	public float destroyFadeOutTime;

	public AudioClip[] destroySounds;

	public bool alternateImageRestrictedByLevel = true;

	public string[] alternateImageNames;

	public float[] alternateImagePercentage;

	public float[] alternateImageCriticalMultiplier;

	protected int alternateImageIndex = -1;

	protected bool hasCollided;

	protected Transform theTransform;

	public DestroyWeaponDelegate destroyWeaponDelegate;

	protected bool isDestroied;

	protected bool isCustomizable;

	protected SkinID currentSkin;

	protected WeaponCustomizationSprite[] weaponCustomizationSprites;

	public int weaponLevelInInt { get; protected set; }

	protected virtual void Awake()
	{
		theTransform = base.transform;
		CheckForBlood();
	}

	protected virtual void Start()
	{
		StartCoroutine("AutoDestoryGameObject");
		SoundManager.instance.PlaySound(creationSounds, base.transform.position);
	}

	protected virtual void Update()
	{
	}

	protected virtual void CheckForBlood()
	{
		if (GameModel.instance.CanDoBlood())
		{
			return;
		}
		if (woundID == WoundID.Bruise || woundID == WoundID.Cut || woundID == WoundID.Swollen)
		{
			woundID = WoundID.NoWound;
		}
		if (explosionPSOnBossPrefab != null)
		{
			for (int i = 0; i < explosionPSOnBossPrefab.Length; i++)
			{
				GameObject gameObject = explosionPSOnBossPrefab[i];
				if (gameObject != null && gameObject.name != null)
				{
					string text = gameObject.name.ToLower();
					if (text.Contains("blood"))
					{
						explosionPSOnBossPrefab[i] = GetExplosionPrefabOnWall();
					}
				}
			}
		}
		if (explosionPSRROnBossPrefab == null)
		{
			return;
		}
		for (int j = 0; j < explosionPSRROnBossPrefab.Length; j++)
		{
			GameObject gameObject2 = explosionPSRROnBossPrefab[j];
			if (gameObject2 != null && gameObject2.name != null)
			{
				string text2 = gameObject2.name.ToLower();
				if (text2.Contains("blood"))
				{
					explosionPSRROnBossPrefab[j] = GetExplosionPrefabOnWall();
				}
			}
		}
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
		weaponLevelInInt = iWeaponLevel;
		SetAlternateImage();
	}

	public virtual void InitializeCustomization(SkinID skinID)
	{
		isCustomizable = true;
		WeaponCustomizationSprite component = GetComponent<WeaponCustomizationSprite>();
		WeaponCustomizationSprite[] componentsInChildren = GetComponentsInChildren<WeaponCustomizationSprite>();
		if (component == null && componentsInChildren != null && componentsInChildren.Length > 0)
		{
			weaponCustomizationSprites = componentsInChildren;
		}
		else if (component != null && (componentsInChildren == null || componentsInChildren.Length <= 0))
		{
			weaponCustomizationSprites = new WeaponCustomizationSprite[1];
			weaponCustomizationSprites[0] = component;
		}
		else
		{
			if (!(component != null) || componentsInChildren == null || componentsInChildren.Length <= 0)
			{
				return;
			}
			weaponCustomizationSprites = new WeaponCustomizationSprite[componentsInChildren.Length + 1];
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				weaponCustomizationSprites[i] = componentsInChildren[i];
			}
			weaponCustomizationSprites[weaponCustomizationSprites.Length - 1] = component;
		}
		currentSkin = skinID;
		WeaponCustomizationSprite[] array = weaponCustomizationSprites;
		foreach (WeaponCustomizationSprite weaponCustomizationSprite in array)
		{
			weaponCustomizationSprite.SetSkin(currentSkin);
		}
		WeaponInfo weaponInfo = GameModel.instance.weaponModel.GetWeaponInfo(weaponID);
		weaponInfo.updatedWeaponSkinDelegate = (WeaponInfo.UpdatedWeaponSkinDelegate)Delegate.Combine(weaponInfo.updatedWeaponSkinDelegate, new WeaponInfo.UpdatedWeaponSkinDelegate(SkinChangeHandler));
	}

	protected virtual void SkinChangeHandler(WeaponID wepID, SkinID sknID)
	{
		if (weaponID != wepID)
		{
			Debug.LogWarning("Mismatched weapon id");
			return;
		}
		currentSkin = sknID;
		WeaponCustomizationSprite[] array = weaponCustomizationSprites;
		foreach (WeaponCustomizationSprite weaponCustomizationSprite in array)
		{
			weaponCustomizationSprite.SetSkin(currentSkin);
		}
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
				SoundManager.instance.PlaySound(collideBossSounds, iCollision.transform.position);
				SendBossDamage(iCollision);
			}
			else if (iCollision.gameObject.tag == GHConst.TAG_WALL || doWallExplosionOnOthers)
			{
				gameObject = GetExplosionPrefabOnWall();
				SoundManager.instance.PlaySound(collideWallSounds, iCollision.transform.position);
			}
			else
			{
				gameObject = GetExplosionPrefabOnWall();
				SoundManager.instance.PlaySound(collideWallSounds, iCollision.transform.position);
			}
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			if (remainPrefabs.Length > 0)
			{
				CreateRemains(iCollision.gameObject, iCollision.transform.position, remainPrefabs[UnityEngine.Random.Range(0, remainPrefabs.Length)]);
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
				vector.z = -0.51026f;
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
		Vector3 iPosition2 = iPosition;
		if (explosionPSInFrontOfBoss)
		{
			iPosition2.z = -0.7f;
		}
		if (iExplosionPrefab != null)
		{
			PlayScene.instance.InstantiateManagedGO(iExplosionPrefab, iPosition2, Quaternion.identity);
		}
		SoundManager.instance.PlaySound(explosionSounds, iPosition);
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
				if (collider.GetComponent<Rigidbody>() != null)
				{
					collider.GetComponent<Rigidbody>().AddTorque(0f, 0f, iTorque);
					collider.GetComponent<Rigidbody>().AddExplosionForce(iForce, iPosition, iRadius, iUpwardMult);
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
		SendBossDamage(iCollider, 1f, 1f, iCanSetExpression);
	}

	protected void SendBossDamage(Collider iCollider, float iCoinMultiplier, float iDamageMultiplier, bool iCanSetExpression)
	{
		BodyPart component = iCollider.gameObject.GetComponent<BodyPart>();
		if (component != null)
		{
			SendBossDamage(component, iCoinMultiplier, iDamageMultiplier, iCanSetExpression);
		}
	}

	protected virtual void SendBossDamage(BodyPart iBodyPart)
	{
		SendBossDamage(iBodyPart, iCanSetExpression: true);
	}

	protected virtual void SendBossDamage(BodyPart iBodyPart, bool iCanSetExpression)
	{
		SendBossDamage(iBodyPart, 1f, 1f, iCanSetExpression);
	}

	protected virtual void SendBossDamage(BodyPart iBodyPart, float iCoinMultiplier, float iDamageMultiplier, bool iCanSetExpression)
	{
		if (iBodyPart != null && iBodyPart.bossScript != null)
		{
			float num = damage[weaponLevelInInt];
			if (alternateImageIndex > -1 && alternateImageIndex < alternateImageCriticalMultiplier.Length && alternateImageCriticalMultiplier[alternateImageIndex] > 0f)
			{
				num *= alternateImageCriticalMultiplier[alternateImageIndex];
			}
			num *= iDamageMultiplier;
			float iCoinPerHit = coinsPerHit[weaponLevelInInt] * iCoinMultiplier;
			float iDropCoinsOnGround = 0f;
			if (UnityEngine.Random.value < num / 200f)
			{
				iDropCoinsOnGround = UnityEngine.Random.Range(2f, 10f);
			}
			iBodyPart.bossScript.AttackBoss(num, iCoinPerHit, woundID, weaponID, iBodyPart, iDropCoinsOnGround, iCanSetExpression);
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
	}

	protected virtual void SetAlternateImage()
	{
		float num = UnityEngine.Random.value;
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
			UnityEngine.Object.Destroy(base.gameObject);
			if (destroyPSPrefab != null)
			{
				PlayScene.instance.InstantiateManagedGO(destroyPSPrefab, base.gameObject.transform.position, Quaternion.identity);
				SoundManager.instance.PlaySound(destroySounds, base.transform.position);
			}
		}
	}

	protected virtual void OnDestroy()
	{
		if (isCustomizable && GameModel.instance.weaponModel.GetWeaponInfo(weaponID) != null)
		{
			WeaponInfo weaponInfo = GameModel.instance.weaponModel.GetWeaponInfo(weaponID);
			weaponInfo.updatedWeaponSkinDelegate = (WeaponInfo.UpdatedWeaponSkinDelegate)Delegate.Remove(weaponInfo.updatedWeaponSkinDelegate, new WeaponInfo.UpdatedWeaponSkinDelegate(SkinChangeHandler));
		}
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
