using System.Collections;
using UnityEngine;

public class StageScript : MonoBehaviour
{
	public StageID stageID = StageID.None;

	public Vector3 defaultSpawnPos = new Vector3(0f, 0f, -0.5f);

	public Vector3 iPadSpawnPos = new Vector3(0f, 0f, -0.5f);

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
		if (GameModel.IsIPad())
		{
			base.transform.position = iPadSpawnPos;
		}
		else
		{
			base.transform.position = defaultSpawnPos;
		}
		SetWallLocations();
		CreateOutterWalls();
		StartCoroutine(SetFloorYSoon());
		StartCoroutine(SetRoofYSoon());
	}

	private void SetWallLocations()
	{
		bool flag = GameModel.IsIPad();
		Vector3 position = PlayScene.instance.mainCamera.transform.position;
		float orthographicSize = PlayScene.instance.mainCamera.orthographicSize;
		float num = PlayScene.instance.mainCamera.aspect * orthographicSize;
		if (topWall != null)
		{
			if (flag && ipadTopWallPOS != Vector3.zero)
			{
				topWall.transform.localPosition = ipadTopWallPOS;
			}
			else if (narrowTopWallPOS != Vector3.zero)
			{
				topWall.transform.localPosition = narrowTopWallPOS;
			}
			else
			{
				Collider component = topWall.GetComponent<Collider>();
				float x = component.bounds.extents.x;
				float y = component.bounds.extents.y;
				Vector3 zero = Vector3.zero;
				zero.x = position.x;
				zero.y = position.y + orthographicSize + y;
				zero.z = component.transform.position.z;
				component.transform.position = zero;
			}
		}
		if (leftWall != null)
		{
			if (flag && ipadLeftWallPOS != Vector3.zero)
			{
				leftWall.transform.localPosition = ipadLeftWallPOS;
			}
			else if (narrowLeftWallPOS != Vector3.zero)
			{
				leftWall.transform.localPosition = narrowLeftWallPOS;
			}
			else
			{
				Collider component2 = leftWall.GetComponent<Collider>();
				float x2 = component2.bounds.extents.x;
				float y2 = component2.bounds.extents.y;
				Vector3 zero2 = Vector3.zero;
				zero2.x = position.x - num - x2;
				zero2.y = position.y;
				zero2.z = component2.transform.position.z;
				component2.transform.position = zero2;
			}
		}
		if (rightWall != null)
		{
			if (flag && ipadRightWallPOS != Vector3.zero)
			{
				rightWall.transform.localPosition = ipadRightWallPOS;
			}
			else if (narrowRightWallPOS != Vector3.zero)
			{
				rightWall.transform.localPosition = narrowRightWallPOS;
			}
			else
			{
				Collider component3 = rightWall.GetComponent<Collider>();
				float x3 = component3.bounds.extents.x;
				float y3 = component3.bounds.extents.y;
				Vector3 zero3 = Vector3.zero;
				zero3.x = position.x + num + x3;
				zero3.y = position.y;
				zero3.z = component3.transform.position.z;
				component3.transform.position = zero3;
			}
		}
		if (bottomWall != null)
		{
			if (flag && ipadBottomWallPOS != Vector3.zero)
			{
				bottomWall.transform.localPosition = ipadBottomWallPOS;
				return;
			}
			if (narrowBottomWallPOS != Vector3.zero)
			{
				bottomWall.transform.localPosition = narrowBottomWallPOS;
				return;
			}
			Collider component4 = bottomWall.GetComponent<Collider>();
			float x4 = component4.bounds.extents.x;
			float y4 = component4.bounds.extents.y;
			Vector3 zero4 = Vector3.zero;
			zero4.x = position.x;
			zero4.y = position.y - orthographicSize - y4;
			zero4.z = component4.transform.position.z;
			component4.transform.position = zero4;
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
		GameObject gameObject = Object.Instantiate(OutterWallPrefab);
		gameObject.GetComponent<BoxCollider>().size = bottomWall.GetComponent<BoxCollider>().size;
		gameObject.transform.parent = bottomWall.transform.parent;
		Vector3 localPosition = bottomWall.transform.localPosition;
		localPosition.y -= outterWallMoveAmount;
		gameObject.transform.localPosition = localPosition;
		GameObject gameObject2 = Object.Instantiate(OutterWallPrefab);
		gameObject2.GetComponent<BoxCollider>().size = topWall.GetComponent<BoxCollider>().size;
		gameObject2.transform.parent = topWall.transform.parent;
		Vector3 localPosition2 = topWall.transform.localPosition;
		localPosition2.y += outterWallMoveAmount;
		gameObject2.transform.localPosition = localPosition2;
		GameObject gameObject3 = Object.Instantiate(OutterWallPrefab);
		gameObject3.GetComponent<BoxCollider>().size = leftWall.GetComponent<BoxCollider>().size;
		gameObject3.transform.parent = leftWall.transform.parent;
		Vector3 localPosition3 = leftWall.transform.localPosition;
		localPosition3.x -= outterWallMoveAmount;
		gameObject3.transform.localPosition = localPosition3;
		GameObject gameObject4 = Object.Instantiate(OutterWallPrefab);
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
