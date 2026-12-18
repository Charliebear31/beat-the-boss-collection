using UnityEngine;

public class WatermelonHalfWeaponScript : FruitWeaponScript
{
	private bool canStab;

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
		Transform transform = iObjectToAttach.transform.FindChild("WatermelonRemainHalf1OnBossPrefab");
		Transform transform2 = iObjectToAttach.transform.FindChild("WatermelonRemainHalf2OnBossPrefab");
		if (transform != null)
		{
			Object.Destroy(transform.gameObject);
		}
		if (transform2 != null)
		{
			Object.Destroy(transform2.gameObject);
		}
		GameObject gameObject = iFruitRemains[0];
		if (isHead && gameObject != null)
		{
			iPos += new Vector3(0f, 0f, -1.002f);
			GameObject gameObject2 = Object.Instantiate(gameObject, iPos, Quaternion.identity) as GameObject;
			Transform transform3 = gameObject2.transform;
			gameObject2.name = gameObject.name;
			transform3.parent = iObjectToAttach.transform;
			transform3.rotation = iObjectToAttach.transform.rotation;
			if (Random.Range(0, 2) == 0)
			{
				transform3.localScale = new Vector3(0f - transform3.localScale.x, transform3.localScale.y, transform3.localScale.z);
			}
		}
		else
		{
			base.ShowFruitRemains(iFruitRemains, iPos, iObjectToAttach, randomScale, randomPos);
		}
	}
}
