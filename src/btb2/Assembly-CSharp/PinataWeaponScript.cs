using UnityEngine;

public class PinataWeaponScript : WeaponScript
{
	public float PinataHitPoint = 300f;

	public GameObject candyPrefab;

	public int[] candyToSpawn = new int[2] { 30, 50 };

	public GameObject RopeTopJoint;

	private float topY = 1f;

	private bool isHanging;

	protected override void Start()
	{
		base.Start();
		topY = PlayScene.instance.getStageRoofY() + 0.2f;
	}

	protected override void Update()
	{
		base.Update();
		if (!isHanging && RopeTopJoint.transform.position.y <= topY)
		{
			HingeJoint hingeJoint = base.gameObject.AddComponent<HingeJoint>();
			hingeJoint.anchor = RopeTopJoint.transform.localPosition;
			hingeJoint.axis = Vector3.back;
			isHanging = true;
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		PinataHitPoint -= sqrMagnitude;
		if (PinataHitPoint <= 0f)
		{
			base.OnCollisionEnter(collision);
		}
	}

	protected override void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		int num = candyToSpawn[base.weaponLevelInInt];
		bool flag = base.weaponLevelInInt == 1 && (double)Random.value < 0.5;
		for (int i = 0; i < num; i++)
		{
			Vector3 vector = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0f, 0.2f), 0f);
			Quaternion rotation = Quaternion.Euler(0f, 0f, Random.Range(0, 360));
			if (candyPrefab != null)
			{
				Object.Instantiate(candyPrefab, iPosition + vector, rotation);
			}
		}
		base.DoExplosion(iExplosionPrefab, iForce, iTorque, iRadius, iUpwardMult, iPosition);
		tk2dSprite component = GetComponent<tk2dSprite>();
		tk2dSpriteDefinition currentSprite = component.CurrentSprite;
		component.SetSprite(currentSprite.name + "Opened");
		Invoke("DestroyWeapon", 3f);
	}
}
