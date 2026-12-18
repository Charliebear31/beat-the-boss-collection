using UnityEngine;

public class PineconeWeaponScript : FruitWeaponScript
{
	private bool isHead;

	protected override void Reset()
	{
		base.Reset();
		lastForever = true;
	}

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (collision.gameObject.name == "head")
		{
			isHead = true;
		}
		base.OnCollisionEnter(collision);
	}

	protected override void ShowFruitRemains(GameObject[] iFruitRemains, Vector3 iPos, GameObject iObjectToAttach, float randomScale, float randomPos)
	{
		if (iFruitRemains == null || iFruitRemains.Length == 0)
		{
			return;
		}
		GameObject gameObject = iFruitRemains[0];
		if (isHead && gameObject != null)
		{
			iPos += new Vector3(0f, 0f, -1.002f);
			GameObject gameObject2 = Object.Instantiate(gameObject, iPos, Quaternion.identity) as GameObject;
			Transform transform = gameObject2.transform;
			gameObject2.name = gameObject.name;
			transform.parent = iObjectToAttach.transform;
			transform.rotation = iObjectToAttach.transform.rotation;
			int num = Random.Range(0, 5);
			Vector3 axis = new Vector3(0f, 0f, -1f);
			switch (num)
			{
			case 1:
				transform.localPosition += new Vector3(-0.83f, -0.11f, 0f);
				transform.RotateAroundLocal(axis, -89.2f);
				break;
			case 2:
				transform.localPosition += new Vector3(0.83f, 0.11f, 0f);
				transform.RotateAroundLocal(axis, 89.2f);
				break;
			case 3:
				transform.localPosition += new Vector3(-0.7f, 0.6f, 0f);
				transform.RotateAroundLocal(axis, 43.1f);
				break;
			case 4:
				transform.localPosition += new Vector3(0.7f, 0.6f, 0f);
				transform.RotateAroundLocal(axis, -43.1f);
				break;
			case 0:
				transform.localPosition += new Vector3(0f, 0.9f, 0f);
				break;
			}
		}
	}
}
