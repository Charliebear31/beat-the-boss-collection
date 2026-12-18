using System.Collections;
using UnityEngine;

public class CardWeaponScript : FPSWeaponScript
{
	protected bool swiped = true;

	public GameObject stillCardPrefab;

	public float attachTime = 5f;

	public float homingForceRandomizerMultiplier = 0.2f;

	public float homingForce = 100f;

	public float homingMaximumSpeed = 2f;

	public float homingRotateSpeed = 500f;

	protected BossScript boss;

	public float spinSpeed = 0.5f;

	protected string cardSpriteName;

	protected WeaponCustomizationSprite[] cardStillCustomiaztionSprites;

	protected override void Start()
	{
		Vector3 localPosition = theTransform.localPosition;
		localPosition.z = -2f;
		theTransform.localPosition = localPosition;
		base.Start();
		boss = PlayScene.instance.GetBoss();
		if (Random.value > 0.5f)
		{
			homingForce -= homingForce * (homingForceRandomizerMultiplier * Random.value);
		}
		else
		{
			homingForce += homingForce * (homingForceRandomizerMultiplier * Random.value);
		}
	}

	protected override void Update()
	{
		if (!swiped)
		{
			return;
		}
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (!(boss == null))
		{
			float num = homingForce * Time.deltaTime * base.gameObject.GetComponent<Rigidbody>().mass;
			Vector3 vector = boss.body.transform.position - base.transform.position;
			base.gameObject.GetComponent<Rigidbody>().AddForce(vector * vector.sqrMagnitude * num, ForceMode.Force);
			if (base.gameObject.GetComponent<Rigidbody>().velocity.magnitude > homingMaximumSpeed)
			{
				base.gameObject.GetComponent<Rigidbody>().velocity = base.gameObject.GetComponent<Rigidbody>().velocity.normalized * homingMaximumSpeed;
			}
			Vector3 angularVelocity = GetComponent<Rigidbody>().angularVelocity;
			angularVelocity.x = spinSpeed;
			angularVelocity.y = spinSpeed;
			angularVelocity.z = spinSpeed;
			GetComponent<Rigidbody>().angularVelocity = angularVelocity;
		}
	}

	protected override IEnumerator LaunchAndAttack()
	{
		Transform mainCamT = PlayScene.instance.mainCamera.transform;
		if (!mirrorScale || targetPosition.x < mainCamT.position.x)
		{
			GHTool.ScaleTo(base.gameObject, new Vector3(initialScale, initialScale, initialScale), 0f);
		}
		else
		{
			GHTool.ScaleTo(base.gameObject, new Vector3(0f - initialScale, initialScale, initialScale), 0f);
		}
		yield return new WaitForSeconds(0.016666f);
		if (!mirrorScale || targetPosition.x < mainCamT.position.x)
		{
			GHTool.ScaleTo(base.gameObject, new Vector3(finalScale, finalScale, finalScale), flyDuration - 0.016666f);
		}
		else
		{
			GHTool.ScaleTo(base.gameObject, new Vector3(0f - finalScale, finalScale, finalScale), flyDuration - 0.016666f);
		}
		startingPos = theTransform.position;
		if (base.gameObject.GetComponent<Rigidbody>().velocity.magnitude > homingMaximumSpeed)
		{
			base.gameObject.GetComponent<Rigidbody>().velocity = base.gameObject.GetComponent<Rigidbody>().velocity.normalized * homingMaximumSpeed;
		}
		yield return new WaitForSeconds(flyDuration / 4f);
		if (swiped)
		{
			Vector3 localPosition = theTransform.localPosition;
			localPosition.z = -0.48f;
			theTransform.localPosition = localPosition;
		}
		yield return new WaitForSeconds(flyDuration * 3f / 4f);
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			swiped = false;
			ResetDestroyTimer(attachTime);
			if (boss == null)
			{
				boss = PlayScene.instance.GetBoss();
			}
			if (!(boss == null))
			{
				Vector3 localPosition = theTransform.localPosition;
				localPosition.z = -0.54f;
				theTransform.localPosition = localPosition;
				Vector3 localScale = base.gameObject.transform.localScale;
				Quaternion rotation = base.gameObject.transform.rotation;
				createCollisionCard(localPosition, localScale, rotation, iCollision);
				DestroyWeapon();
			}
		}
	}

	protected override void SetAlternateImage()
	{
		float num = Random.value;
		int num2 = alternateImagePercentage.Length;
		int num3 = 1;
		if (alternateImageRestrictedByLevel && base.weaponLevelInInt < num3 && num2 > base.weaponLevelInInt)
		{
			num2 = base.weaponLevelInInt;
		}
		tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
		if (component != null)
		{
			cardSpriteName = component.CurrentSprite.name;
		}
		for (int i = 0; i < num2; i++)
		{
			if (num > alternateImagePercentage[i])
			{
				num -= alternateImagePercentage[i];
				continue;
			}
			if (component != null && i < alternateImageNames.Length && alternateImageNames[i] != null && alternateImageNames[i].Trim() != string.Empty)
			{
				int spriteIdByName = component.GetSpriteIdByName(alternateImageNames[i]);
				if (spriteIdByName > 0)
				{
					component.spriteId = spriteIdByName;
					base.gameObject.name = base.gameObject.name + "_" + alternateImageNames[i];
					alternateImageIndex = i;
					cardSpriteName = alternateImageNames[i];
				}
			}
			break;
		}
	}

	public void createCollisionCard(Vector3 cardPosition, Vector3 cardScale, Quaternion cardRotation, Collision iCollision)
	{
		if (!(stillCardPrefab != null))
		{
			return;
		}
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(stillCardPrefab, isPermanent: false);
		if (!(gameObject != null))
		{
			return;
		}
		gameObject.transform.position = cardPosition;
		gameObject.transform.rotation = cardRotation;
		GHTool.ScaleTo(gameObject.gameObject, new Vector3(cardScale.x, cardScale.y, cardScale.z), 0f);
		tk2dSprite component = gameObject.gameObject.GetComponent<tk2dSprite>();
		if (component != null && cardSpriteName != null)
		{
			int spriteIdByName = component.GetSpriteIdByName(cardSpriteName);
			if (spriteIdByName > 0)
			{
				component.spriteId = spriteIdByName;
				gameObject.name = gameObject.name + "_" + cardSpriteName;
			}
		}
		if ((double)Random.value < 0.25 && base.weaponLevelInInt == 1)
		{
			Debug.Log("Weapon Level:" + base.weaponLevelInInt);
			gameObject.gameObject.GetComponent<Collider>().enabled = false;
			Rigidbody component2 = gameObject.gameObject.GetComponent<Rigidbody>();
			Object.Destroy(component2);
			boss.AttachToBoss(gameObject.gameObject, iCollision.gameObject);
		}
		if (isCustomizable && gameObject != null)
		{
			InitializeStillCustomization(currentSkin, gameObject);
		}
	}

	public virtual void InitializeStillCustomization(SkinID skinID, GameObject newCard)
	{
		WeaponCustomizationSprite component = newCard.GetComponent<WeaponCustomizationSprite>();
		WeaponCustomizationSprite[] componentsInChildren = newCard.GetComponentsInChildren<WeaponCustomizationSprite>();
		if (component == null && componentsInChildren != null && componentsInChildren.Length > 0)
		{
			cardStillCustomiaztionSprites = componentsInChildren;
		}
		else if (component != null && (componentsInChildren == null || componentsInChildren.Length <= 0))
		{
			cardStillCustomiaztionSprites = new WeaponCustomizationSprite[1];
			cardStillCustomiaztionSprites[0] = component;
		}
		else
		{
			if (!(component != null) || componentsInChildren == null || componentsInChildren.Length <= 0)
			{
				return;
			}
			cardStillCustomiaztionSprites = new WeaponCustomizationSprite[componentsInChildren.Length + 1];
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				cardStillCustomiaztionSprites[i] = componentsInChildren[i];
			}
			cardStillCustomiaztionSprites[cardStillCustomiaztionSprites.Length - 1] = component;
		}
		currentSkin = skinID;
		WeaponCustomizationSprite[] array = cardStillCustomiaztionSprites;
		foreach (WeaponCustomizationSprite weaponCustomizationSprite in array)
		{
			weaponCustomizationSprite.SetSkin(currentSkin);
		}
	}
}
