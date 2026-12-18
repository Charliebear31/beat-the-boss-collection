using UnityEngine;

public class GumWeaponScript : FruitWeaponScript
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
			BossController bossController = collision.gameObject.GetComponent<BodyPart>().bossController;
			bossController.PlayChewingAnimation();
			Transform transform = collision.transform.FindChild("GumBubblePrefab");
			if (transform == null)
			{
				Transform transform2 = collision.transform;
				GameObject gameObject = Object.Instantiate(prefabFruitRemainsOnHead[0]) as GameObject;
				gameObject.name = "GumBubblePrefab";
				gameObject.transform.parent = transform2;
				gameObject.transform.localScale = new Vector3(0f, 0f, 0f);
				gameObject.transform.localPosition = new Vector3(0f, -0.42f, -0.54f - transform2.position.z);
				gameObject.transform.rotation = transform2.rotation;
				GumBubbleScript component = gameObject.GetComponent<GumBubbleScript>();
				component.SetCurrentLevel(currentLevel);
				component.damage = damage[currentLevel];
				component.coinsPerHit = coinsPerHit[currentLevel];
				component.bossController = transform2.gameObject.GetComponent<BodyPart>().bossController;
				transform = gameObject.transform;
			}
			GumBubbleScript component2 = transform.gameObject.GetComponent<GumBubbleScript>();
			if (component2.canAddMoreGum)
			{
				component2.AddGumCount();
				DestroyWeapon();
			}
		}
	}
}
