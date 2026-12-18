using System.Collections;
using UnityEngine;

public class StageScript : MonoBehaviour
{
	public StageID stageID = StageID.None;

	public Vector3 defaultSpawnPos = new Vector3(0f, 0f, -0.5f);

	public GameObject OutterWallPrefab;

	public GameObject bottomWall;

	public GameObject topWall;

	public GameObject leftWall;

	public GameObject rightWall;

	public Vector3 narrowTopWallPOS;

	public Vector3 narrowBottomWallPOS;

	public Vector3 narrowLeftWallPOS;

	public Vector3 narrowRightWallPOS;

	public Vector3 ipadTopWallPOS;

	public Vector3 ipadBottomWallPOS;

	public Vector3 ipadLeftWallPOS;

	public Vector3 ipadRightWallPOS;

	private float outterWallMoveAmount = 0.1f;

	public float floorY { get; private set; }

	public float roofY { get; private set; }

	protected virtual void Awake()
	{
	}

	protected virtual void Start()
	{
		if (bottomWall == null)
		{
			Debug.LogError("Bottom Wall Reference missing!");
		}
		SetWallLocations();
		CreateOutterWalls();
		StartCoroutine(SetFloorYSoon());
		StartCoroutine(SetRoofYSoon());
	}

	private void SetWallLocations()
	{
		if (GameModel.screenRatio == ScreenRatio.iPhoneNarrow)
		{
			if (topWall != null && narrowTopWallPOS != Vector3.zero)
			{
				topWall.transform.localPosition = narrowTopWallPOS;
			}
			if (bottomWall != null && narrowBottomWallPOS != Vector3.zero)
			{
				bottomWall.transform.localPosition = narrowBottomWallPOS;
			}
			if (leftWall != null && narrowLeftWallPOS != Vector3.zero)
			{
				leftWall.transform.localPosition = narrowLeftWallPOS;
			}
			if (rightWall != null && narrowRightWallPOS != Vector3.zero)
			{
				rightWall.transform.localPosition = narrowRightWallPOS;
			}
		}
		else if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			if (topWall != null && ipadTopWallPOS != Vector3.zero)
			{
				topWall.transform.localPosition = ipadTopWallPOS;
			}
			if (bottomWall != null && ipadBottomWallPOS != Vector3.zero)
			{
				bottomWall.transform.localPosition = ipadBottomWallPOS;
			}
			if (leftWall != null && ipadLeftWallPOS != Vector3.zero)
			{
				leftWall.transform.localPosition = ipadLeftWallPOS;
			}
			if (rightWall != null && ipadRightWallPOS != Vector3.zero)
			{
				rightWall.transform.localPosition = ipadRightWallPOS;
			}
		}
	}

	protected virtual IEnumerator SetFloorYSoon()
	{
		yield return new WaitForSeconds(0.5f);
		floorY = bottomWall.transform.position.y + bottomWall.GetComponent<BoxCollider>().size.y / 2f;
	}

	protected virtual IEnumerator SetRoofYSoon()
	{
		yield return new WaitForSeconds(0.5f);
		roofY = topWall.transform.position.y - topWall.GetComponent<BoxCollider>().size.y / 2f;
	}

	protected virtual void Update()
	{
	}

	protected virtual void CreateOutterWalls()
	{
		GameObject gameObject = Object.Instantiate(OutterWallPrefab) as GameObject;
		gameObject.GetComponent<BoxCollider>().size = bottomWall.GetComponent<BoxCollider>().size;
		gameObject.transform.parent = bottomWall.transform.parent;
		Vector3 localPosition = bottomWall.transform.localPosition;
		localPosition.y -= outterWallMoveAmount;
		gameObject.transform.localPosition = localPosition;
		GameObject gameObject2 = Object.Instantiate(OutterWallPrefab) as GameObject;
		gameObject2.GetComponent<BoxCollider>().size = topWall.GetComponent<BoxCollider>().size;
		gameObject2.transform.parent = topWall.transform.parent;
		Vector3 localPosition2 = topWall.transform.localPosition;
		localPosition2.y += outterWallMoveAmount;
		gameObject2.transform.localPosition = localPosition2;
		GameObject gameObject3 = Object.Instantiate(OutterWallPrefab) as GameObject;
		gameObject3.GetComponent<BoxCollider>().size = leftWall.GetComponent<BoxCollider>().size;
		gameObject3.transform.parent = leftWall.transform.parent;
		Vector3 localPosition3 = leftWall.transform.localPosition;
		localPosition3.x -= outterWallMoveAmount;
		gameObject3.transform.localPosition = localPosition3;
		GameObject gameObject4 = Object.Instantiate(OutterWallPrefab) as GameObject;
		gameObject4.GetComponent<BoxCollider>().size = rightWall.GetComponent<BoxCollider>().size;
		gameObject4.transform.parent = rightWall.transform.parent;
		Vector3 localPosition4 = rightWall.transform.localPosition;
		localPosition4.x += outterWallMoveAmount;
		gameObject4.transform.localPosition = localPosition4;
	}

	public bool IsBackWall(Vector3 iPos)
	{
		bool result = false;
		iPos.z = 1f;
		Collider[] array = Physics.OverlapSphere(iPos, 0.01f);
		for (int i = 0; i < array.Length; i++)
		{
			GameObject gameObject = array[i].gameObject;
			if (gameObject.layer == 16)
			{
				result = true;
				break;
			}
		}
		return result;
	}
}
