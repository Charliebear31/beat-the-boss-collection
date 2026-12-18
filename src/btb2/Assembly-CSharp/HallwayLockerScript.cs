using System.Collections;
using UnityEngine;

public class HallwayLockerScript : StageObjectScript
{
	public enum LockerState
	{
		LOCKER_LOCKED,
		LOCKER_CLOSED,
		LOCKER_OPEN
	}

	public GameObject grenadeGO;

	public GameObject boomSmoke;

	public AudioClip soundBoom;

	public GameObject collisionPS;

	public AudioClip[] soundNerdHello = new AudioClip[3];

	public AudioClip[] soundNerdGoodbye = new AudioClip[3];

	public AudioClip[] soundHit = new AudioClip[3];

	public AudioClip[] soundUnlock = new AudioClip[3];

	public static HallwayLockerScript theNerdLocker = null;

	public static ArrayList lockers = new ArrayList();

	public static ArrayList bellLockers = new ArrayList();

	public static ArrayList keyLockers = new ArrayList();

	public static int totalBellPossibilities = 13;

	public static int totalKeyPossibilities = 14;

	public static bool nerdFound = false;

	public static float closedRotation = 28f;

	public static float openedRotation = 80f;

	public bool potentialKeyLocker;

	public bool potentialBellLocker;

	public bool nerdLocker;

	public GameObject top;

	public GameObject mid;

	public GameObject botBack;

	public GameObject botFront;

	public GameObject lockerDoor;

	protected bool animating;

	protected bool hasMidContent;

	protected bool openedBefore;

	protected bool hasKey;

	public GameObject[] contentsTop = new GameObject[1];

	public GameObject[] contentsMid = new GameObject[1];

	public GameObject[] contentsBot = new GameObject[1];

	public GameObject[] contentsBotBck = new GameObject[1];

	public float topSpawnChance = 0.5f;

	public float midSpawnChance = 0.5f;

	public float botSpawnChance = 0.5f;

	public float botBckSpawnChance = 0.5f;

	public int nerdSpawnChance = 500;

	protected GameObject aKey;

	protected GameObject aBell;

	protected Vector3 aKeyOriginalPos;

	protected Vector3 aBellOriginalPos;

	public GameObject stageHallwayBellPrefab;

	public GameObject stageHallwayKeyPrefab;

	public GameObject NerdIndicator;

	public GameObject stageHallwayNerdPrefab;

	public GameObject nerd { get; set; }

	public LockerState state { get; private set; }

	protected override void Start()
	{
		base.Start();
		state = LockerState.LOCKER_LOCKED;
		if (lockers.Count > 27)
		{
			lockers.RemoveRange(0, lockers.Count);
			lockers.TrimToSize();
		}
		lockers.Add(this);
		canClick = true;
		if (nerdLocker)
		{
			theNerdLocker = this;
			nerdLocker = false;
			SetInitialNerdLocker();
		}
		if (potentialBellLocker)
		{
			bellLockers.Add(this);
			if (bellLockers.Count >= totalBellPossibilities)
			{
				MonoBehaviour.print("----- Final Bell Locker -----");
				int index = Random.Range(0, bellLockers.Count);
				hasKey = true;
				GameObject gameObject = Object.Instantiate(stageHallwayBellPrefab) as GameObject;
				gameObject.transform.parent = base.transform;
				Transform transform = gameObject.transform;
				Vector3 position = ((HallwayLockerScript)bellLockers[index]).botFront.transform.position;
				position.y += 0.08f;
				position.z -= 0.1f;
				transform.position = position;
				((HallwayLockerScript)bellLockers[index]).aBell = gameObject;
				((HallwayLockerScript)bellLockers[index]).aBellOriginalPos = transform.position;
				transform.position = GHConst.POS_OFF_SCREEN;
				bellLockers.RemoveRange(0, bellLockers.Count);
				bellLockers.TrimToSize();
			}
		}
		if (!potentialKeyLocker)
		{
			return;
		}
		keyLockers.Add(this);
		if (keyLockers.Count >= totalKeyPossibilities && GameModel.instance.GetStageSavedVar(StageID.Hallway, StageSavedVar.PlaygroundTestPylonFlicked) == 0 && theNerdLocker != null)
		{
			int num = Random.Range(0, keyLockers.Count);
			if (theNerdLocker == (HallwayLockerScript)keyLockers[num])
			{
				num--;
				MonoBehaviour.print("Changed " + num);
			}
			hasKey = true;
			GameObject gameObject2 = Object.Instantiate(stageHallwayKeyPrefab) as GameObject;
			gameObject2.transform.parent = base.transform;
			Transform transform2 = gameObject2.transform;
			Vector3 position2 = ((HallwayLockerScript)keyLockers[num]).botFront.transform.position;
			position2.y += 0.08f;
			position2.z -= 0.1f;
			transform2.position = position2;
			HallwayKeyScript component = gameObject2.GetComponent<HallwayKeyScript>();
			component.dragToObject = theNerdLocker;
			((HallwayLockerScript)keyLockers[num]).aKey = gameObject2;
			((HallwayLockerScript)keyLockers[num]).aKeyOriginalPos = transform2.position;
			transform2.position = GHConst.POS_OFF_SCREEN;
			keyLockers.RemoveRange(0, keyLockers.Count);
			keyLockers.TrimToSize();
		}
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		if (!nerdLocker || nerdFound || GameModel.instance.GetStageSavedVar(StageID.Hallway, StageSavedVar.PlaygroundTestPylonFlicked) != 0)
		{
			Unlock();
			canClick = false;
		}
	}

	private void PopulateLockerWithContents()
	{
		GameObject gameObject = null;
		if (Random.Range(0f, 1f) < topSpawnChance)
		{
			gameObject = (GameObject)Object.Instantiate(contentsTop[Random.Range(0, contentsTop.Length)]);
			gameObject.transform.position += top.transform.position;
			gameObject.transform.parent = base.transform;
		}
		if (Random.Range(0f, 1f) < midSpawnChance && !nerdLocker)
		{
			hasMidContent = true;
			gameObject = (GameObject)Object.Instantiate(contentsMid[Random.Range(0, contentsMid.Length)]);
			gameObject.transform.position += mid.transform.position;
			gameObject.transform.parent = base.transform;
		}
		if (Random.Range(0f, 1f) < botSpawnChance && !hasKey)
		{
			gameObject = (GameObject)Object.Instantiate(contentsBot[Random.Range(0, contentsBot.Length)]);
			gameObject.transform.position += botFront.transform.position;
			gameObject.transform.position += new Vector3(0f, 0f, -0.05f);
			gameObject.transform.parent = base.transform;
		}
		if (Random.Range(0f, 1f) < botBckSpawnChance)
		{
			gameObject = (GameObject)Object.Instantiate(contentsBotBck[Random.Range(0, contentsBotBck.Length)]);
			gameObject.transform.position += botBack.transform.position;
			gameObject.transform.parent = base.transform;
		}
	}

	public void SetInitialNerdLocker()
	{
		if (!nerdLocker)
		{
			nerdLocker = true;
			GameObject gameObject = Object.Instantiate(NerdIndicator) as GameObject;
			gameObject.transform.parent = base.transform;
			gameObject.transform.position += theTransform.position;
			gameObject.transform.rotation = lockerDoor.transform.rotation;
			gameObject.transform.parent = lockerDoor.transform;
		}
	}

	protected override void Update()
	{
		base.Update();
	}

	public IEnumerator SetAnimating(float timeToWait)
	{
		animating = true;
		yield return new WaitForSeconds(timeToWait + 0.3f);
		animating = false;
	}

	public bool Unlock()
	{
		float iDuration = 0.7f;
		canClick = false;
		if (state == LockerState.LOCKER_OPEN || state == LockerState.LOCKER_CLOSED || animating)
		{
			return false;
		}
		GHTool.PlaySound(soundUnlock[Random.Range(0, soundUnlock.Length)], theTransform.position);
		BoxCollider component = GetComponent<BoxCollider>();
		component.center = new Vector3(-0.06f, 0f, 0f);
		component.size = new Vector3(0.2f, 0.82f, 3.42f);
		state = LockerState.LOCKER_CLOSED;
		GHTool.Rotate(lockerDoor, lockerDoor.transform.rotation.eulerAngles, new Vector3(0f, 0f - closedRotation, 0f), iDuration);
		StartCoroutine(SetAnimating(iDuration));
		return true;
	}

	public bool Open(float speed)
	{
		if (state == LockerState.LOCKER_OPEN || state == LockerState.LOCKER_LOCKED || animating)
		{
			return false;
		}
		if (aKey != null)
		{
			aKey.transform.position = aKeyOriginalPos;
		}
		if (aBell != null && GameModel.instance.GetStageSavedVar(StageID.Hallway, StageSavedVar.PlaygroundSeasawPartCollect) == 0)
		{
			aBell.transform.position = aBellOriginalPos;
		}
		if (!openedBefore)
		{
			PopulateLockerWithContents();
			openedBefore = true;
		}
		if ((nerdLocker || (nerdFound && !hasMidContent && Random.Range(0, 1000) < nerdSpawnChance)) && nerd == null)
		{
			nerdFound = true;
			nerdLocker = true;
			nerd = Object.Instantiate(stageHallwayNerdPrefab) as GameObject;
			nerd.transform.position += theTransform.position;
			nerd.transform.parent = base.transform;
			nerd.GetComponent<HallwayNerdScript>().parentLocker = this;
		}
		if (nerdLocker)
		{
			GHTool.PlaySound(soundNerdHello[Random.Range(0, soundNerdHello.Length)], theTransform.position);
		}
		GHTool.PlaySound(soundHit[Random.Range(0, soundHit.Length)], theTransform.position);
		state = LockerState.LOCKER_OPEN;
		GHTool.Rotate(lockerDoor, lockerDoor.transform.rotation.eulerAngles, new Vector3(0f, 0f - openedRotation, 0f), speed);
		StartCoroutine(SetAnimating(speed));
		return true;
	}

	public bool Close(float speed)
	{
		if (state == LockerState.LOCKER_CLOSED || state == LockerState.LOCKER_LOCKED || animating)
		{
			return false;
		}
		if (aKey != null)
		{
			aKey.transform.position = GHConst.POS_OFF_SCREEN;
		}
		if (aBell != null && GameModel.instance.GetStageSavedVar(StageID.Hallway, StageSavedVar.PlaygroundSeasawPartCollect) == 0)
		{
			aBell.transform.position = GHConst.POS_OFF_SCREEN;
		}
		if (nerdLocker)
		{
			GHTool.PlaySound(soundNerdGoodbye[Random.Range(0, soundNerdGoodbye.Length)], theTransform.position);
		}
		GHTool.PlaySound(soundHit[Random.Range(0, soundHit.Length)], theTransform.position);
		state = LockerState.LOCKER_CLOSED;
		GHTool.Rotate(lockerDoor, lockerDoor.transform.rotation.eulerAngles, new Vector3(0f, 0f - closedRotation, 0f), speed);
		StartCoroutine(SetAnimating(speed));
		return true;
	}

	protected void OnTriggerEnter(Collider other)
	{
		Rigidbody rigidbody = other.gameObject.rigidbody;
		float num = 4.5f;
		float num2 = 7f;
		if (other.gameObject.tag == "BodyPart" && rigidbody.velocity.magnitude > num)
		{
			float num3 = Mathf.Clamp(rigidbody.velocity.magnitude, num, num2);
			float num4 = 0.4f;
			float num5 = 0.06f;
			num3 = (1f - (num3 - num) / (num2 - num)) * (num4 - num5) + num5;
			if (rigidbody.velocity.x < 0f)
			{
				if (Close(num3) && collisionPS != null)
				{
					PlayScene.instance.InstantiateManagedGO(collisionPS, other.transform.position, other.transform.rotation);
				}
			}
			else if (rigidbody.velocity.x >= 0f && Open(num3) && collisionPS != null)
			{
				PlayScene.instance.InstantiateManagedGO(collisionPS, other.transform.position, other.transform.rotation);
			}
		}
		if ((bool)other.gameObject.GetComponent<WeaponScript>() && other.gameObject.GetComponent<WeaponScript>().weaponID == grenadeGO.GetComponent<WeaponScript>().weaponID && nerdLocker && state == LockerState.LOCKER_OPEN)
		{
			other.gameObject.GetComponent<WeaponScript>().DestroyWeapon();
			Close(0.1f);
			StartCoroutine(LockerBoom());
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective34).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective34);
			}
		}
	}

	private IEnumerator LockerBoom()
	{
		yield return new WaitForSeconds(1f);
		GHTool.PlaySound(soundBoom, nerd.transform.position);
		PlayScene.instance.InstantiateManagedGO(boomSmoke, nerd.transform.position, Quaternion.identity);
		Object.Destroy(nerd);
		nerd = null;
		nerdLocker = false;
	}
}
