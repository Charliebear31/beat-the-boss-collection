using System.Collections;
using UnityEngine;

public class EvilSatoSanWeaponScript : WeaponScript
{
	public GameObject leftHandGO;

	public GameObject rightHandGO;

	public Rigidbody dragForceRigidbody;

	private float dragForce = 800f;

	private float actionTimer;

	private float ACTION_TIMER_WAIT = 2f;

	public tk2dSprite expression;

	public GameObject[] allWeaponPrefabs;

	private GameObject leftHandWeapon;

	private GameObject rightHandWeapon;

	private float THROW_LEFT_WEAPON_CHANCE = 0.33f;

	private float THROW_RIGHT_WEAPON_CHANCE = 0.33f;

	private float THROW_BOTH_WEAPON_CHANCE = 0.34f;

	private bool needToGrabNewWeapon = true;

	private FixedJoint leftHandJoint;

	private FixedJoint rightHandJoint;

	protected override void Start()
	{
		base.Start();
		actionTimer = ACTION_TIMER_WAIT;
		if (currentLevel == 0)
		{
			ACTION_TIMER_WAIT = 4f;
		}
		else if (currentLevel == 1)
		{
			ACTION_TIMER_WAIT = 3f;
		}
		else if (currentLevel == 2)
		{
			ACTION_TIMER_WAIT = 1.5f;
		}
	}

	protected override void Update()
	{
		base.Update();
		DoStandUpAction();
		if (actionTimer < 0f)
		{
			DoOneAction();
			actionTimer = ACTION_TIMER_WAIT;
		}
		else
		{
			actionTimer -= Time.deltaTime;
		}
	}

	private void DoStandUpAction()
	{
		dragForceRigidbody.AddForce(new Vector3(0f, dragForce * Time.deltaTime, 0f), ForceMode.Acceleration);
	}

	private void DoOneAction()
	{
		if (needToGrabNewWeapon)
		{
			SpawnWeaponAction();
			needToGrabNewWeapon = false;
			return;
		}
		float value = Random.value;
		if (value < THROW_LEFT_WEAPON_CHANCE)
		{
			TossWeaponAction(HandType.LeftHand);
			return;
		}
		if (value < THROW_LEFT_WEAPON_CHANCE + THROW_RIGHT_WEAPON_CHANCE)
		{
			TossWeaponAction(HandType.RightHand);
			return;
		}
		if (value < THROW_LEFT_WEAPON_CHANCE + THROW_RIGHT_WEAPON_CHANCE + THROW_BOTH_WEAPON_CHANCE)
		{
			TossWeaponAction(HandType.BothHands);
			return;
		}
		float num = 200f;
		float y = 400f;
		dragForceRigidbody.AddForce(new Vector3(Random.Range(0f - num, num), y, 0f), ForceMode.Acceleration);
	}

	private void TossWeaponAction(HandType iHandType)
	{
		StartCoroutine(TossWeaponEnum(iHandType));
	}

	private IEnumerator TossWeaponEnum(HandType iHandType)
	{
		float handWaveForce = 1000f;
		float moveX = 100f;
		float jumpY = 0f;
		dragForceRigidbody.AddForce(new Vector3(Random.Range(0f - moveX, moveX), jumpY, 0f), ForceMode.Acceleration);
		leftHandGO.rigidbody.AddForce(new Vector3(0f - handWaveForce, handWaveForce, 0f), ForceMode.Acceleration);
		rightHandGO.rigidbody.AddForce(new Vector3(handWaveForce, handWaveForce, 0f), ForceMode.Acceleration);
		expression.spriteId = expression.GetSpriteIdByName("Expression_1_2_0");
		yield return new WaitForSeconds(0.1f);
		TossWeapon(iHandType);
		yield return new WaitForSeconds(0.2f);
		leftHandGO.rigidbody.AddForce(new Vector3(0f - handWaveForce, 0f - handWaveForce, 0f), ForceMode.Acceleration);
		rightHandGO.rigidbody.AddForce(new Vector3(handWaveForce, 0f - handWaveForce, 0f), ForceMode.Acceleration);
		expression.spriteId = expression.GetSpriteIdByName("Expression_1_0_0");
	}

	private void TossWeapon(HandType iHandType)
	{
		needToGrabNewWeapon = true;
		bool flag = false;
		bool flag2 = false;
		switch (iHandType)
		{
		case HandType.LeftHand:
			flag = true;
			break;
		case HandType.RightHand:
			flag2 = true;
			break;
		case HandType.BothHands:
			flag = true;
			flag2 = true;
			break;
		}
		if (flag && leftHandWeapon != null)
		{
			Object.Destroy(leftHandJoint);
			WeaponScript component = leftHandWeapon.GetComponent<WeaponScript>();
			ThrowOneSpecificWeapon(component);
			leftHandWeapon = null;
		}
		if (flag2 && rightHandWeapon != null)
		{
			Object.Destroy(rightHandJoint);
			WeaponScript component2 = rightHandWeapon.GetComponent<WeaponScript>();
			ThrowOneSpecificWeapon(component2);
			rightHandWeapon = null;
		}
	}

	private void ThrowOneSpecificWeapon(WeaponScript iWeaponScript)
	{
		iWeaponScript.enabled = true;
		if (iWeaponScript.collider != null)
		{
			iWeaponScript.collider.enabled = true;
		}
		GHDraggableObject component = iWeaponScript.gameObject.GetComponent<GHDraggableObject>();
		if (component != null)
		{
			component.enabled = true;
		}
		iWeaponScript.transform.localScale = new Vector3(1f, 1f, 1f);
		Vector3 position = iWeaponScript.transform.position;
		position.z = -0.54f;
		iWeaponScript.transform.parent = null;
		iWeaponScript.transform.position = position;
		if (iWeaponScript != null)
		{
			iWeaponScript.InitialLaunch(Vector3.zero, 50f);
		}
		new MessageAddWeaponToArray(WeaponArray.Projectile, iWeaponScript.gameObject);
	}

	private void SpawnWeaponAction()
	{
		StartCoroutine(DoGetWeaponEnum());
	}

	private IEnumerator DoGetWeaponEnum()
	{
		float handWaveForce = 1000f;
		float moveX = 100f;
		float jumpY = 0f;
		dragForceRigidbody.AddForce(new Vector3(Random.Range(0f - moveX, moveX), jumpY, 0f), ForceMode.Acceleration);
		leftHandGO.rigidbody.AddForce(new Vector3(0f - handWaveForce, handWaveForce, 0f), ForceMode.Acceleration);
		rightHandGO.rigidbody.AddForce(new Vector3(handWaveForce, handWaveForce, 0f), ForceMode.Acceleration);
		expression.spriteId = expression.GetSpriteIdByName("Expression_1_2_0");
		yield return new WaitForSeconds(0.3f);
		SpawnWeaponsOnHands();
		leftHandGO.rigidbody.AddForce(new Vector3(0f - handWaveForce, 0f - handWaveForce, 0f), ForceMode.Acceleration);
		rightHandGO.rigidbody.AddForce(new Vector3(handWaveForce, 0f - handWaveForce, 0f), ForceMode.Acceleration);
		expression.spriteId = expression.GetSpriteIdByName("Expression_1_0_0");
	}

	private void SpawnWeaponsOnHands()
	{
		float num = 0.5f;
		float num2 = 0.3f;
		if (leftHandWeapon == null)
		{
			leftHandWeapon = Object.Instantiate(GetRandomWeaponPrefab()) as GameObject;
			leftHandWeapon.transform.parent = leftHandGO.transform;
			leftHandWeapon.transform.localPosition = new Vector3(0f - num2, 0f, -0.1f);
			leftHandWeapon.transform.localScale = new Vector3(num, num, num);
			leftHandJoint = leftHandWeapon.AddComponent<FixedJoint>();
			leftHandJoint.connectedBody = leftHandGO.rigidbody;
			WeaponScript component = leftHandWeapon.GetComponent<WeaponScript>();
			if (component != null)
			{
				component.enabled = false;
				if (component.collider != null)
				{
					component.collider.enabled = false;
				}
			}
			GHDraggableObject component2 = leftHandWeapon.GetComponent<GHDraggableObject>();
			if (component2 != null)
			{
				component2.enabled = false;
			}
		}
		if (!(rightHandWeapon == null))
		{
			return;
		}
		rightHandWeapon = Object.Instantiate(GetRandomWeaponPrefab()) as GameObject;
		rightHandWeapon.transform.parent = rightHandGO.transform;
		rightHandWeapon.transform.localPosition = new Vector3(num2, 0f, -0.1f);
		rightHandWeapon.transform.localScale = new Vector3(num, num, num);
		rightHandJoint = rightHandWeapon.AddComponent<FixedJoint>();
		rightHandJoint.connectedBody = rightHandGO.rigidbody;
		WeaponScript component3 = rightHandWeapon.GetComponent<WeaponScript>();
		if (component3 != null)
		{
			component3.enabled = false;
			if (component3.collider != null)
			{
				component3.collider.enabled = false;
			}
		}
		GHDraggableObject component4 = rightHandWeapon.GetComponent<GHDraggableObject>();
		if (component4 != null)
		{
			component4.enabled = false;
		}
	}

	private GameObject GetRandomWeaponPrefab()
	{
		int num = 3;
		int num2 = 5;
		int max = allWeaponPrefabs.Length;
		if (currentLevel == 0)
		{
			if (allWeaponPrefabs.Length > num)
			{
				max = num;
			}
		}
		else if (currentLevel == 1 && allWeaponPrefabs.Length > num2)
		{
			max = num2;
		}
		return allWeaponPrefabs[Random.Range(0, max)];
	}
}
