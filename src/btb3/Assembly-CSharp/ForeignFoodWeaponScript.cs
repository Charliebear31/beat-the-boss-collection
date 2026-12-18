using System.Collections;
using UnityEngine;

public class ForeignFoodWeaponScript : ExchangelableFoodWeaponScript
{
	public int poopNum = 10;

	public int diarrheaForce = 50;

	public GameObject pooPS;

	public GameObject pooRainbowPS;

	public GameObject smellyPrefab;

	public AudioClip[] pooSound;

	public float pooTime = 1f;

	protected GameObject instatiatedSmellyPrefab;

	protected GameObject instatiatedPooPrefab;

	protected static int eatNum;

	protected bool pooping;

	protected bool destroyable = true;

	protected BossScript boss;

	protected bool isCombinationCorrect;

	protected override void Start()
	{
		boss = PlayScene.instance.GetBoss();
		base.Start();
		pooping = false;
		if (smellyPrefab != null)
		{
			instatiatedSmellyPrefab = PlayScene.instance.InstantiateManagedGO(smellyPrefab, theTransform.position, Quaternion.identity);
		}
	}

	protected override void Update()
	{
		base.Update();
		if (pooping)
		{
			addDiarrhea();
		}
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (instatiatedSmellyPrefab != null)
		{
			instatiatedSmellyPrefab.transform.position = theTransform.position;
		}
	}

	protected virtual void incrementEatNum(int foodEaten)
	{
		eatNum++;
		GameObject gameObject = null;
		if (CheckFruitRemains(boss.transform) && CheckDessertRemains(boss.transform))
		{
			gameObject = pooRainbowPS;
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia28, 1);
		}
		if (eatNum >= poopNum)
		{
			gameObject = pooPS;
		}
		if (!(gameObject != null))
		{
			return;
		}
		destroyable = false;
		eatNum = 0;
		StartCoroutine(endPoop());
		pooping = true;
		hideFood();
		if (pooPS != null && boss != null && !boss.IsBossDead())
		{
			Vector3 position = boss.bodyTransform.position;
			position.z = -0.48f;
			if (instatiatedPooPrefab != null)
			{
				Object.Destroy(instatiatedPooPrefab);
			}
			Debug.Log("Pooping");
			GameObject gameObject2 = (instatiatedPooPrefab = PlayScene.instance.InstantiateManagedGO(gameObject, position, Quaternion.identity));
			if (gameObject2 == null)
			{
				Debug.Log("null!!!!!!!!");
			}
			else
			{
				Debug.Log(string.Concat(gameObject2, "time", Time.time));
			}
		}
		SoundManager.instance.PlaySound(pooSound, base.transform.position);
	}

	protected virtual void addDiarrhea()
	{
		if (boss != null && !boss.IsBossDead())
		{
			Vector3 zero = Vector3.zero;
			zero = (boss.headTransform.position - boss.bodyTransform.position).normalized;
			boss.body.gameObject.GetComponent<Rigidbody>().AddForce(zero * diarrheaForce, ForceMode.Impulse);
			if (instatiatedPooPrefab != null)
			{
				Vector3 position = boss.bodyTransform.position;
				position.z = -0.48f;
				instatiatedPooPrefab.transform.position = position;
			}
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (isCombinationCorrect && iCollision.gameObject == PlayScene.instance.GetBoss().head.gameObject)
		{
			Debug.Log("OBJECTIVE FEED THE BOSSS");
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia29, 1);
			PlayScene.instance.GetBoss().PlayChewingAction(4);
			Object.Destroy(base.gameObject);
		}
		SauceGunWeaponScript component = iCollision.gameObject.GetComponent<SauceGunWeaponScript>();
		if (component != null)
		{
			if (chosenSpriteNum <= 5 && component.WeaponNumber == 2)
			{
				Debug.Log("Sushi");
				isCombinationCorrect = true;
			}
			if (isCombinationCorrect)
			{
				instatiatedSmellyPrefab.SetActive(value: false);
				velocityToExplode = 1000f;
				destroyTime = 30f;
				Debug.Log("Sauce");
				return;
			}
		}
		float sqrMagnitude = iCollision.relativeVelocity.sqrMagnitude;
		if (!destroyable)
		{
			return;
		}
		if (sqrMagnitude >= velocityToExplode)
		{
			int num = chosenSpriteNum / basicSpriteNum + 1;
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				incrementEatNum(chosenSpriteNum / basicSpriteNum + 1);
			}
			if (destroyable)
			{
				base.OnCollisionEnter(iCollision);
			}
		}
		else
		{
			base.OnCollisionEnter(iCollision);
		}
	}

	protected virtual IEnumerator endPoop()
	{
		yield return new WaitForSeconds(pooTime);
		pooping = false;
		DestroyWeapon();
	}

	protected virtual void hideFood()
	{
		Collider component = base.gameObject.GetComponent<Collider>();
		if (component != null)
		{
			Object.Destroy(component);
		}
		tk2dSprite component2 = GetComponent<tk2dSprite>();
		if (component2 != null)
		{
			Object.Destroy(component2);
		}
		if (instatiatedSmellyPrefab != null)
		{
			Object.Destroy(instatiatedSmellyPrefab);
		}
	}

	protected virtual bool CheckFruitRemains(Transform checkingTransform)
	{
		Debug.Log("name:" + checkingTransform.name);
		foreach (Transform item in checkingTransform)
		{
			if (item.name == "FruitRemainsPrefab(Clone)" || CheckFruitRemains(item))
			{
				return true;
			}
		}
		return false;
	}

	protected virtual bool CheckDessertRemains(Transform checkingTransform)
	{
		foreach (Transform item in checkingTransform)
		{
			if (item.name == "RedFoodRemainsPrefab(Clone)" || item.name == "ChocolateRemainsPrefab(Clone)" || CheckDessertRemains(item))
			{
				return true;
			}
		}
		return false;
	}

	protected override void OnDestroy()
	{
		if (instatiatedSmellyPrefab != null)
		{
			Object.Destroy(instatiatedSmellyPrefab);
		}
		if (instatiatedPooPrefab != null)
		{
			Object.Destroy(instatiatedPooPrefab);
		}
		base.OnDestroy();
	}
}
