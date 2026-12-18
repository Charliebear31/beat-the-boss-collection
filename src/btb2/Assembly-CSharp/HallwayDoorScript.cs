using UnityEngine;

public class HallwayDoorScript : StageObjectScript
{
	private const float HEAD_STAND_UP_FORCE = 700f;

	private const float BODY_STAND_UP_FORCE = 300f;

	private const float fakeiDelta = 0.01666f;

	public GameObject hitBossPS;

	public AudioClip openSound;

	public AudioClip closeSound;

	public AudioClip hitBossSound;

	public AudioClip hitObjectSound;

	public string spriteDoorClosed;

	public string spriteDoorOpened;

	public Transform doorOpenColTran;

	protected Vector3 doorCloseColPos;

	private bool isDoorClosed;

	protected Rigidbody head;

	protected Rigidbody body;

	protected Rigidbody[] bodyList;

	public float baseForce = 150f;

	public float bossForce = 3f;

	public float otherForce = 0.2f;

	public bool launchRight = true;

	private float rocketManMaxForce = 1000f;

	private float rocketManForce = 1000f;

	private float rocketManForceDiff = 1f;

	private float counterForceMax = -800f;

	private float counterForce = -800f;

	protected override void Start()
	{
		base.Start();
		doorCloseColPos = GetComponent<BoxCollider>().center;
		isDoorClosed = true;
	}

	protected override void Update()
	{
		base.Update();
		if (!(head != null))
		{
			return;
		}
		float num = 1f;
		if (!launchRight)
		{
			num = -1f;
		}
		head.AddForce(0f, -11.662f, 0f, ForceMode.Acceleration);
		body.AddForce(0f, -4.9979997f, 0f, ForceMode.Acceleration);
		head.AddForce(new Vector3(rocketManForce * num, 0f, 0f));
		Rigidbody[] array = bodyList;
		foreach (Rigidbody rigidbody in array)
		{
			if (rigidbody.name != "head")
			{
				rigidbody.AddForce(new Vector3(counterForce / 10f * num, 0f, 0f));
			}
			if (rigidbody.angularDrag < 32f && rocketManForce < rocketManMaxForce * 0.95f)
			{
				rigidbody.angularDrag += 32f;
			}
		}
		rocketManForce -= rocketManForceDiff;
		rocketManForceDiff += 0.6f;
		counterForce = rocketManForce / rocketManMaxForce * counterForceMax;
		if (counterForce > 0f)
		{
			counterForce = 0f;
		}
		if (rocketManForce < rocketManMaxForce * 0.8f)
		{
			head.useGravity = true;
		}
		if (!(rocketManForce < 0f))
		{
			return;
		}
		Rigidbody[] array2 = bodyList;
		foreach (Rigidbody rigidbody2 in array2)
		{
			rigidbody2.useGravity = true;
			if (rigidbody2.angularDrag >= 32f)
			{
				rigidbody2.angularDrag -= 32f;
			}
		}
		head = null;
		rocketManForce = rocketManMaxForce;
		rocketManForceDiff = 1f;
		counterForce = counterForceMax;
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		if (isDoorClosed)
		{
			OpenDoor();
			bool flag = false;
			bool flag2 = false;
			Collider[] array = Physics.OverlapSphere(base.transform.position, 1.2f);
			for (int i = 0; i < array.Length; i++)
			{
				GameObject gameObject = array[i].gameObject;
				Rigidbody rigidbody = gameObject.rigidbody;
				if (!(rigidbody != null))
				{
					continue;
				}
				float num = 1f;
				if (!launchRight)
				{
					num = -1f;
				}
				if (gameObject.tag == GHConst.TAG_BODY_PART)
				{
					if (gameObject.name == "head")
					{
						PlayScene.instance.InstantiateManagedGO(hitBossPS, new Vector3(array[i].transform.position.x, array[i].transform.position.y, gameObject.transform.position.z + 0.05f), gameObject.transform.rotation);
					}
					flag = true;
					if (gameObject.name == "head")
					{
						rigidbody.AddForce(num * baseForce * bossForce, Random.Range(40, 50), 0f, ForceMode.Impulse);
						head = gameObject.GetComponent<Rigidbody>();
						Transform parent = gameObject.transform.parent;
						bodyList = parent.GetComponentsInChildren<Rigidbody>();
						Rigidbody[] array2 = bodyList;
						foreach (Rigidbody rigidbody2 in array2)
						{
							if (rigidbody2.gameObject.name == "body")
							{
								body = rigidbody2;
							}
							rigidbody2.useGravity = false;
						}
					}
				}
				else
				{
					flag2 = true;
					rigidbody.AddForce(num * baseForce * otherForce, Random.Range(0, 30), 0f, ForceMode.Impulse);
				}
				if (flag)
				{
					GHTool.PlaySound(hitBossSound, theTransform.position, 0.3f);
				}
				if (flag2)
				{
					GHTool.PlaySound(hitObjectSound, theTransform.position);
				}
			}
		}
		else
		{
			CloseDoor();
		}
	}

	public void OpenDoor()
	{
		isDoorClosed = false;
		GHTool.PlaySound(openSound, base.transform.position);
		GHTool.SwitchImageTo(base.gameObject, spriteDoorOpened);
		if ((bool)GetComponent<BoxCollider>() && doorOpenColTran != null)
		{
			GetComponent<BoxCollider>().center = doorOpenColTran.localPosition;
		}
	}

	public void CloseDoor()
	{
		isDoorClosed = true;
		GHTool.PlaySound(closeSound, base.transform.position);
		GHTool.SwitchImageTo(base.gameObject, spriteDoorClosed);
		if ((bool)GetComponent<BoxCollider>())
		{
			GetComponent<BoxCollider>().center = doorCloseColPos;
		}
	}
}
