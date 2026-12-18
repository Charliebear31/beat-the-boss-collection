using System;
using UnityEngine;

public class FlyingBirdWeaponManager : WeaponManager
{
	public GameObject birdBody;

	public GameObject birdNeck;

	protected bool touchingScreen;

	protected bool birdSwiped;

	protected BossScript boss;

	protected float headRadius;

	protected float bodyLength;

	protected float neckLength;

	protected Vector3 bodyLocalPosition = Vector3.zero;

	protected Vector3 neckLocalPosition = Vector3.zero;

	protected Vector3 neckLocalScale = Vector3.zero;

	protected override void Start()
	{
		base.Start();
		boss = PlayScene.instance.GetBoss();
		birdSwiped = false;
		if (birdBody != null && birdNeck != null)
		{
			bodyLocalPosition = birdBody.transform.localPosition;
			neckLocalPosition = birdNeck.transform.localPosition;
			neckLocalScale = birdNeck.transform.localScale;
			SphereCollider component = base.gameObject.GetComponent<SphereCollider>();
			CapsuleCollider component2 = birdNeck.GetComponent<CapsuleCollider>();
			CapsuleCollider component3 = birdBody.GetComponent<CapsuleCollider>();
			if (component != null && component3 != null && component2 != null)
			{
				headRadius = component.radius;
				bodyLength = component3.height;
				neckLength = component2.height;
			}
		}
		touchingScreen = false;
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		bool flag = false;
		if (!boss)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (iTouchType == TouchType.OnBegan && !touchingScreen)
		{
			birdSwiped = false;
			touchingScreen = true;
			Vector3 aimVector = Vector3.zero;
			if (boss != null)
			{
				aimVector = (iBeganPos - boss.head.transform.position).normalized;
			}
			Vector3 position = iBeganPos;
			position.z = -0.48f;
			theTransform.position = position;
			if (birdBody != null && birdNeck != null)
			{
				birdBody.transform.localPosition = bodyLocalPosition;
				birdNeck.transform.localPosition = neckLocalPosition;
				birdNeck.transform.localScale = neckLocalScale;
			}
			RotateBird(aimVector);
		}
		else if (iTouchType == TouchType.OnMoved && touchingScreen)
		{
			RotateAndStretchBird(theTransform.position, iEndedPos);
		}
		else if (iTouchType == TouchType.OnEnded && touchingScreen)
		{
			touchingScreen = false;
			flag = true;
			theTransform.position = GHConst.POS_OFF_SCREEN;
		}
		if (flag)
		{
			WeaponScript weaponScript = CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, launchForce, iTouchType);
			if (!(weaponScript == null))
			{
				Vector3 vector = iBeganPos - iEndedPos;
				vector.z = 0f;
			}
		}
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		bool flag = false;
		if (currentWeaponCount < maximumCount[num] || maximumCount[num] < 0 || !maxCountPreventsCreation)
		{
			flag = true;
		}
		if (flag && maximumCount[num] > 0 && currentWeaponCount >= maximumCount[num] && !maxCountPreventsCreation && weaponPrefab.GetComponent<WeaponScript>() != null)
		{
			WeaponManagerHandler.RemoveWeaponGO(weaponID, weaponPrefab.GetComponent<WeaponScript>().destroyTime);
		}
		if (flag)
		{
			GameObject gameObject = null;
			gameObject = ((!registerWeapon) ? UnityEngine.Object.Instantiate(weaponPrefab) : WeaponManagerHandler.InstantiateWeapon(weaponPrefab));
			if (gameObject != null)
			{
				weaponScript = gameObject.GetComponent<WeaponScript>();
				WeaponScript weaponScript2 = weaponScript;
				weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				weaponScript.InitWeaponScript(iBeganPos, num);
				LaunchWeapon(weaponScript, iBeganPos - iEndedPos, iLaunchForce, tapToAutoAim);
			}
		}
		if (isCustomizable && weaponScript != null)
		{
			weaponScript.InitializeCustomization(currentSkin);
		}
		return weaponScript;
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		Vector3 zero = Vector3.zero;
		zero = iLaunchVector;
		FlyingBirdWeaponScript component = iWeaponScript.gameObject.GetComponent<FlyingBirdWeaponScript>();
		if (component != null)
		{
			component.birdSwiped = birdSwiped;
		}
		iWeaponScript.GetComponent<Rigidbody>().AddForce(zero.normalized * iLaunchForce * zero.magnitude, ForceMode.Acceleration);
		if (zero != Vector3.zero)
		{
			Quaternion rotation = Quaternion.LookRotation(zero, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			iWeaponScript.transform.rotation = rotation;
		}
		else
		{
			iWeaponScript.transform.rotation = base.transform.rotation;
		}
	}

	protected virtual void RotateBird(Vector3 aimVector)
	{
		if (aimVector != Vector3.zero)
		{
			Quaternion rotation = Quaternion.LookRotation(aimVector, new Vector3(0f, 0f, 1f));
			rotation.x = 0f;
			rotation.y = 0f;
			base.gameObject.transform.rotation = rotation;
		}
	}

	protected virtual void RotateAndStretchBird(Vector3 iBeganPos, Vector3 iEndedPos)
	{
		theTransform.position = iBeganPos;
		iEndedPos.z = theTransform.position.z;
		Vector3 vector = iEndedPos - theTransform.position;
		if (vector != Vector3.zero)
		{
			Quaternion rotation = Quaternion.LookRotation(vector, new Vector3(0f, 0f, 1f));
			rotation.x = 0f;
			rotation.y = 0f;
			base.gameObject.transform.rotation = rotation;
		}
		if (vector.magnitude > headRadius + bodyLength / 2f)
		{
			birdSwiped = true;
			birdBody.transform.position = iEndedPos;
			Vector3 localPosition = birdBody.transform.localPosition;
			localPosition.x = bodyLocalPosition.x;
			localPosition.z = bodyLocalPosition.z;
			birdBody.transform.localPosition = localPosition;
			birdNeck.transform.position = (iEndedPos + theTransform.position) / 2f;
			Vector3 localPosition2 = birdNeck.transform.localPosition;
			localPosition2.x = neckLocalPosition.x;
			localPosition2.z = neckLocalPosition.z;
			birdNeck.transform.localPosition = localPosition2;
			birdNeck.transform.localScale = new Vector3(1f, vector.magnitude / neckLength, 1f);
			birdNeck.transform.localScale = new Vector3(1f, vector.magnitude / neckLength, 1f);
		}
	}
}
