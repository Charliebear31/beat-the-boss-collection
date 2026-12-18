using System;
using UnityEngine;

public class WoodenCrateWeaponScript : WeaponScript
{
	public WeaponID weaponNeeded;

	public int numOfShards = 3;

	public Color shardColor = Color.white;

	public GameObject[] explosionPS = new GameObject[2];

	public float velocityToExplode = 2.5f;

	public bool showPSOnWall;

	public AudioClip ExpSound;

	public GameObject backSp;

	public GameObject backSp1;

	protected bool isTnt;

	public float woodenCrateRemainExplosionForce = 10f;

	public GameObject CrateRemains;

	public GameObject CrateRemains1;

	public GameObject CrateRemains2;

	protected WeaponCustomizationSprite[] remainsCustomiaztionSprites;

	private bool exploded;

	protected GameObject[] allShards;

	public string CrateImageName = "WoodenCrate_Texture_Tnt";

	protected float woodenCrateExpolsionScale;

	protected override void Start()
	{
		base.Start();
		if (base.weaponLevelInInt == 1 && UnityEngine.Random.value < 0.5f && backSp != null && backSp1 != null)
		{
			GHTool.SwitchImageTo(backSp, CrateImageName);
			GHTool.SwitchImageTo(backSp1, CrateImageName + "_gradient");
			weaponCustomizationSprites[0].SetSkin(currentSkin);
			isTnt = true;
		}
	}

	public void WoodRemainsSpread(Vector3 ExplosionPosition)
	{
		if (!(CrateRemains != null))
		{
			return;
		}
		Vector3 position = ExplosionPosition;
		position.z = -0.541f;
		for (int i = -2; i <= 2; i++)
		{
			if (CrateRemains != null && CrateRemains1 != null && CrateRemains2 != null)
			{
				float value = UnityEngine.Random.value;
				GameObject gameObject = ((value < 0.25f) ? WeaponManagerHandler.InstantiateWeapon(CrateRemains, isPermanent: false) : ((!(value < 0.5f)) ? WeaponManagerHandler.InstantiateWeapon(CrateRemains2, isPermanent: false) : WeaponManagerHandler.InstantiateWeapon(CrateRemains1, isPermanent: false)));
				gameObject.transform.position = position;
				if (isTnt)
				{
					woodenCrateExpolsionScale = 1f;
				}
				else
				{
					woodenCrateExpolsionScale = 0.3f;
				}
				gameObject.GetComponent<Rigidbody>().AddRelativeForce(new Vector3(-150 * i, 0f, 0f) * woodenCrateExpolsionScale * Mathf.Abs(woodenCrateRemainExplosionForce));
				InitializeRemainsCustomization(currentSkin, gameObject);
				FlammableScript component = gameObject.GetComponent<FlammableScript>();
				FlammableScript component2 = GetComponent<FlammableScript>();
				if (component != null && component2 != null && component2.isOnFire)
				{
					component.SetOnFire();
				}
			}
		}
	}

	public virtual void InitializeRemainsCustomization(SkinID skinID, GameObject remains)
	{
		WeaponCustomizationSprite component = remains.GetComponent<WeaponCustomizationSprite>();
		WeaponCustomizationSprite[] componentsInChildren = remains.GetComponentsInChildren<WeaponCustomizationSprite>();
		if (component == null && componentsInChildren != null && componentsInChildren.Length > 0)
		{
			remainsCustomiaztionSprites = componentsInChildren;
		}
		else if (component != null && (componentsInChildren == null || componentsInChildren.Length <= 0))
		{
			remainsCustomiaztionSprites = new WeaponCustomizationSprite[1];
			remainsCustomiaztionSprites[0] = component;
		}
		else
		{
			if (!(component != null) || componentsInChildren == null || componentsInChildren.Length <= 0)
			{
				return;
			}
			remainsCustomiaztionSprites = new WeaponCustomizationSprite[componentsInChildren.Length + 1];
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				remainsCustomiaztionSprites[i] = componentsInChildren[i];
			}
			remainsCustomiaztionSprites[remainsCustomiaztionSprites.Length - 1] = component;
		}
		currentSkin = skinID;
		WeaponCustomizationSprite[] array = remainsCustomiaztionSprites;
		foreach (WeaponCustomizationSprite weaponCustomizationSprite in array)
		{
			weaponCustomizationSprite.SetSkin(currentSkin);
		}
	}

	protected override void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		Vector3 position = iPosition;
		if (explosionPSInFrontOfBoss)
		{
			position.z = -0.7f;
		}
		if (iExplosionPrefab != null)
		{
			UnityEngine.Object.Instantiate(iExplosionPrefab, position, Quaternion.identity);
		}
		if (isTnt && collideBossSounds[1] != null)
		{
			SoundManager.instance.PlaySound(collideBossSounds[1], base.transform.position);
		}
		else if (collideBossSounds[0] != null)
		{
			SoundManager.instance.PlaySound(collideBossSounds[0], base.transform.position);
		}
		if (explosionForce > 1f)
		{
			Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
			Collider[] array2 = array;
			foreach (Collider collider in array2)
			{
				if (!(collider == null) && collider.GetComponent<Rigidbody>() != null)
				{
					collider.GetComponent<Rigidbody>().AddExplosionForce(iForce, iPosition, iRadius, iUpwardMult);
				}
			}
		}
		WoodRemainsSpread(iPosition);
		DestroyWeapon();
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (!exploded)
		{
			float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
			if (collision.gameObject.tag == "BodyPart" && sqrMagnitude >= velocityToExplode / 3f)
			{
				SendBossDamage(collision);
			}
			if (sqrMagnitude >= velocityToExplode)
			{
				exploded = true;
				if (isTnt)
				{
					GameObject gameObject = PlayScene.instance.InstantiateManagedGO(explosionPSOnBossPrefab[1], base.transform.position, Quaternion.identity);
				}
				else
				{
					GameObject gameObject2 = PlayScene.instance.InstantiateManagedGO(explosionPSOnBossPrefab[0], base.transform.position, Quaternion.identity);
					if (UnityEngine.Random.value < 0.5f && PlayScene.instance.GetBoss().currentHP < 50f)
					{
						PlayScene.instance.GetBoss().PlayDizzyAction();
					}
				}
				DoExplosion(explosionPS[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.transform.position);
			}
		}
		if (collision.gameObject.tag == GHConst.TAG_WALL && collideWallSounds != null)
		{
			SoundManager.instance.PlaySound(collideWallSounds, base.transform.position);
		}
	}

	public override void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
	{
		base.InitWeaponScript(iWeaponPosition, iWeaponLevel);
		FlammableScript component = GetComponent<FlammableScript>();
		if (component != null)
		{
			component.onFireDelegate = (FlammableScript.OnFireDelegate)Delegate.Combine(component.onFireDelegate, new FlammableScript.OnFireDelegate(OnFireStart));
		}
	}

	private void OnFireStart()
	{
		ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia14, 1);
	}

	public override void DestroyWeapon()
	{
		base.DestroyWeapon();
	}
}
