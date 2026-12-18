using System.Collections;
using UnityEngine;

public class HighSchoolVPScript : StageObjectScript
{
	public AudioClip vpDoorHitSound;

	public AudioClip[] vpHitSound;

	public string[] vpHitImageName;

	public string vpImageName;

	public float maxTimeBetween = 60f;

	public float minTimeBetween = 30f;

	public float deltaTimeBetween;

	public float rndTimeBetween;

	public HighSchoolRightDoorScript theDoor;

	public GameObject theArm;

	protected Vector3 moveBy = new Vector3(-1f, 0f, 0f);

	protected Vector3 rotateBy = new Vector3(0f, 0f, 35f);

	protected float timeToTween = 1f;

	protected float timeInClass = 3f;

	protected float timeToWave = 0.25f;

	protected int waveCounter;

	protected Vector3 rotateArmBy = new Vector3(0f, 0f, 20f);

	protected bool isWalkingin;

	protected bool isHit;

	protected Vector3 startingPos;

	protected override void Start()
	{
		base.Start();
		isHit = false;
		isWalkingin = false;
		startingPos = theTransform.localPosition;
		deltaTimeBetween = maxTimeBetween - minTimeBetween;
		rndTimeBetween = Random.value * deltaTimeBetween + minTimeBetween;
		StartCoroutine("DelayTryToWalkIn");
	}

	protected IEnumerator DelayTryToWalkIn()
	{
		yield return new WaitForSeconds(rndTimeBetween);
		if (isHit)
		{
			GHTool.SwitchImageTo(base.gameObject, vpImageName);
			isHit = false;
		}
		if (theDoor != null && theDoor.isDoorOpen())
		{
			GHTool.MoveBy(base.gameObject, moveBy, timeToTween);
			GHTool.RotateBy(base.gameObject, rotateBy, timeToTween);
			isWalkingin = true;
			waveCounter = 0;
			StartCoroutine("DelayRotateArm", timeToTween);
			StartCoroutine("DelayWalkOut", timeToTween + timeInClass);
		}
		else
		{
			rndTimeBetween = Random.value * deltaTimeBetween + minTimeBetween;
			StartCoroutine("DelayTryToWalkIn");
		}
	}

	protected IEnumerator DelayWalkOut(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		MonoBehaviour.print("DelayWalkOut");
		GHTool.MoveBy(base.gameObject, -moveBy, timeToTween);
		GHTool.RotateBy(base.gameObject, -rotateBy, timeToTween);
		StartCoroutine("DoneWalkOut", timeToTween);
		rndTimeBetween = Random.value * deltaTimeBetween + minTimeBetween + timeToTween;
		StartCoroutine("DelayTryToWalkIn");
	}

	protected IEnumerator DoneWalkOut(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		isWalkingin = false;
	}

	protected IEnumerator DelayRotateArm(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		if (waveCounter % 2 == 0)
		{
			GHTool.RotateBy(theArm, -rotateArmBy, timeToWave);
		}
		else
		{
			GHTool.RotateBy(theArm, rotateArmBy, timeToWave);
		}
		waveCounter++;
		if (waveCounter < 4)
		{
			StartCoroutine("DelayRotateArm", timeToWave);
		}
	}

	protected void OnTriggerEnter(Collider iCollider)
	{
		if (!isHit && isWalkingin)
		{
			if ((bool)iCollider.GetComponent<WeaponScript>())
			{
				MonoBehaviour.print("Weapon" + iCollider.GetComponent<WeaponScript>().name);
			}
			else
			{
				MonoBehaviour.print("Collision with something else");
			}
			isHit = true;
			int num = Random.Range(0, vpHitImageName.Length);
			GHTool.SwitchImageTo(base.gameObject, vpHitImageName[num]);
			GHTool.PlaySound(vpHitSound[num], base.transform.position);
		}
	}

	public void resetTheVP()
	{
		StopCoroutine("DelayTryToWalkIn");
		StopCoroutine("DelayRotateArm");
		StopCoroutine("DelayWalkOut");
		GHTool.StopAnimation(base.gameObject);
		if (isWalkingin)
		{
			GHTool.PlaySound(vpDoorHitSound, base.transform.position);
			isWalkingin = false;
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective9).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective9);
			}
		}
		base.transform.localPosition = startingPos;
		base.transform.rotation = Quaternion.identity;
		theArm.transform.rotation = Quaternion.identity;
		rndTimeBetween = Random.value * deltaTimeBetween + minTimeBetween;
		StartCoroutine("DelayTryToWalkIn");
	}
}
