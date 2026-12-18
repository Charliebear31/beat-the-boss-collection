using UnityEngine;

public class GiantPumpkinPieceWeaponScript : FruitWeaponScript
{
	public float CHANCE_ON_BOSS_HEAD;

	public GameObject pumpkinOnHeadPrefab;

	protected override void Start()
	{
		base.Start();
		if (pumpkinOnHeadPrefab == null)
		{
			Debug.LogError("pumpkinOnHeadPrefab/pumpkinTopHalfPrefab/pumpkinBottomHalfPrefab is NULL");
		}
	}

	protected override void Update()
	{
		base.Update();
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (pumpkinOnHeadPrefab == null)
		{
			Debug.LogError("pumpkinOnHeadPrefab/pumpkinTopHalfPrefab/pumpkinBottomHalfPrefab is NULL");
		}
		base.OnCollisionEnter(iCollision);
		float sqrMagnitude = iCollision.relativeVelocity.sqrMagnitude;
		if (!(sqrMagnitude >= velocityToExplode))
		{
			return;
		}
		float value = Random.value;
		if (iCollision.gameObject.name == "head" && value < CHANCE_ON_BOSS_HEAD)
		{
			bool flag = false;
			Transform transform = iCollision.transform.FindChild(GiantPumpkinWeaponScript.PUMPKIN_PIECE_ON_HEAD_NAME);
			Transform transform2 = iCollision.transform.FindChild(GiantPumpkinWeaponScript.PUMPKIN_FULL_ON_HEAD_NAME);
			if (transform2 == null)
			{
				flag = true;
			}
			if (transform != null)
			{
				flag = true;
				Object.Destroy(transform.gameObject);
			}
			if (flag)
			{
				GameObject gameObject = Object.Instantiate(pumpkinOnHeadPrefab) as GameObject;
				Transform transform3 = gameObject.transform;
				gameObject.name = GiantPumpkinWeaponScript.PUMPKIN_PIECE_ON_HEAD_NAME;
				transform3.parent = iCollision.transform;
				transform3.localPosition = new Vector3(0.03f, 0.4f, -0.08f);
				transform3.localScale = new Vector3(1.25f, 1.25f, 1.25f);
				transform3.rotation = iCollision.transform.rotation;
				if (Random.Range(0, 2) == 0)
				{
					transform3.localScale = new Vector3(0f - transform3.localScale.x, transform3.localScale.y, transform3.localScale.z);
				}
			}
		}
		DestroyWeapon();
	}
}
