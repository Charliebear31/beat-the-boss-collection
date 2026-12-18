using UnityEngine;

public class MarioPlantWeaponScript : FruitWeaponScript
{
	private double updateTime = 0.02;

	private double timestamp;

	private bool directionflag;

	private bool isDisabled;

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
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (isDisabled)
		{
			return;
		}
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (collision.gameObject.tag == "BodyPart")
		{
			SendBossDamage(collision);
			GHUtility.PlaySound(collideBossSounds, base.transform.position);
			if (GetCurrentExplosionPrefab() != null)
			{
				Vector3 iPosition = (base.transform.position + collision.transform.position) / 2f;
				iPosition.z = -0.7f;
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, iPosition);
			}
			float num = 1f;
			float num2 = 0.3f;
		}
		if (collision.gameObject.name == "Bottom Wall" || collision.gameObject.name == "Left Wall" || collision.gameObject.name == "Right Wall")
		{
			GameObject gameObject = Object.Instantiate(prefabFruitRemainsOnHead[0], base.gameObject.transform.position, Quaternion.identity) as GameObject;
			gameObject.GetComponent<MarioPlantReferenceScript>().FlowerHead.GetComponent<MeleeWeaponScript>().currentLevel = currentLevel;
			if (collision.gameObject.name == "Left Wall")
			{
				gameObject.transform.Rotate(0f, 0f, -90f);
			}
			else if (collision.gameObject.name == "Right Wall")
			{
				gameObject.transform.Rotate(0f, 0f, 90f);
			}
			gameObject.transform.parent = base.transform;
			base.rigidbody.isKinematic = true;
			isDisabled = true;
			setInvis();
		}
	}

	public void setInvis()
	{
		tk2dSprite component = GetComponent<tk2dSprite>();
		component.spriteId = 0;
	}
}
