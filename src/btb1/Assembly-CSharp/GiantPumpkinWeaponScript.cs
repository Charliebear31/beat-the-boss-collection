using UnityEngine;

public class GiantPumpkinWeaponScript : FruitWeaponScript
{
	public GameObject eyes;

	public float CHANCE_ON_BOSS_HEAD;

	public GameObject pumpkinOnHeadPrefab;

	public GameObject pumpkinTopHalfPrefab;

	public GameObject pumpkinBottomHalfPrefab;

	public static string PUMPKIN_PIECE_ON_HEAD_NAME = "PUMPKIN_PIECE_ON_HEAD";

	public static string PUMPKIN_FULL_ON_HEAD_NAME = "PUMPKIN_FULL_ON_HEAD";

	protected override void Start()
	{
		base.Start();
		if (pumpkinOnHeadPrefab == null)
		{
			Debug.LogError("pumpkinOnHeadPrefab/pumpkinTopHalfPrefab/pumpkinBottomHalfPrefab is NULL");
		}
		float value = Random.value;
		if (value < 0.5f)
		{
			eyes.transform.localScale = new Vector3(1f, -1f, 1f);
		}
	}

	protected override void Update()
	{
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
			Transform transform = iCollision.transform.FindChild(PUMPKIN_PIECE_ON_HEAD_NAME);
			Transform transform2 = iCollision.transform.FindChild(PUMPKIN_FULL_ON_HEAD_NAME);
			if (transform2 != null)
			{
				Object.Destroy(transform2.gameObject);
			}
			if (transform != null)
			{
				Object.Destroy(transform.gameObject);
			}
			GameObject gameObject = Object.Instantiate(pumpkinOnHeadPrefab) as GameObject;
			Transform transform3 = gameObject.transform;
			gameObject.name = PUMPKIN_FULL_ON_HEAD_NAME;
			transform3.parent = iCollision.transform;
			transform3.localPosition = new Vector3(0.03f, 0.14f, -0.54f);
			transform3.localScale = new Vector3(1.2f, 1.2f, 1.2f);
			transform3.rotation = iCollision.transform.rotation;
			gameObject.hingeJoint.connectedBody = iCollision.gameObject.rigidbody;
			if (Random.Range(0, 2) == 0)
			{
				transform3.localScale = new Vector3(0f - transform3.localScale.x, transform3.localScale.y, transform3.localScale.z);
			}
		}
		else
		{
			new MessageCreateWeapon(WeaponType.PumpkinPiece, currentLevel + 3, base.gameObject.transform.position, 1);
			new MessageCreateWeapon(WeaponType.PumpkinPiece, currentLevel + 3, base.gameObject.transform.position, 2);
			DestroyWeapon();
		}
	}
}
