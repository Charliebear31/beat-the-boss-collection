using UnityEngine;

public class MarioPlantBiteWeaponScript : MonoBehaviour
{
	private double updateTime = 0.03;

	private double timestamp;

	private bool directionflag;

	public GameObject JumpPoint;

	public float jumpTime = 1f;

	private double Jumptimestamp;

	private bool isGrounded = true;

	public int jumpFource = 100;

	public int jumpForwardForce = 500;

	public int jumpMultitude = 5;

	public int jumpShock = 1;

	private bool hasBite;

	private int bodyPartBitten;

	private bool hasBitten;

	private double biteTimeStamp;

	public float biteTime = 12f;

	private double smashTimeStamp;

	public float smashForce = 7000f;

	public float smashTime = 5f;

	public GameObject swingJoint;

	public GameObject self;

	private FixedJoint jointReference;

	private void Start()
	{
	}

	private void Update()
	{
		if (hasBite)
		{
			self.GetComponent<AudioRepeat>().volume = 0f;
		}
		if ((double)Time.fixedTime - smashTimeStamp > (double)smashTime && hasBite)
		{
			smashTimeStamp = Time.time;
			if (Random.Range(0, 100) < 50)
			{
				base.gameObject.GetComponent<Rigidbody>().AddForce(smashForce, 0f, 0f);
			}
			else
			{
				base.gameObject.GetComponent<Rigidbody>().AddForce(0f - smashForce, 0f, 0f);
			}
		}
		if ((double)Time.fixedTime - biteTimeStamp > (double)biteTime && hasBite)
		{
			detatchBoss();
			hasBite = false;
			GHSpriteAnimationScript component = GetComponent<GHSpriteAnimationScript>();
			component.isAnimating = true;
			base.gameObject.GetComponent<AudioRepeat>().volume = 1f;
		}
		if ((double)Time.fixedTime - Jumptimestamp > (double)jumpTime && !hasBite)
		{
			Jumptimestamp = Time.time;
			if (directionflag)
			{
				base.gameObject.GetComponent<Rigidbody>().AddForce(jumpForwardForce, 0f, 0f);
				base.gameObject.GetComponent<Rigidbody>().AddForce(0f, jumpFource, 0f);
			}
			else
			{
				base.gameObject.GetComponent<Rigidbody>().AddForce(-jumpForwardForce, 0f, 0f);
				base.gameObject.GetComponent<Rigidbody>().AddForce(0f, jumpFource, 0f);
			}
		}
		if ((double)Time.fixedTime - timestamp > updateTime && !hasBite)
		{
			timestamp = Time.time;
			Vector3 forward = GameController.instance.currentBossRef.head.transform.position - base.transform.position;
			if (GameController.instance.currentBossRef.head.transform.position.x > base.transform.position.x && !directionflag)
			{
				Vector3 localScale = base.transform.localScale;
				localScale.x *= -1f;
				base.transform.localScale = localScale;
				directionflag = true;
			}
			else if (GameController.instance.currentBossRef.head.transform.position.x < base.transform.position.x && directionflag)
			{
				Vector3 localScale2 = base.transform.localScale;
				localScale2.x *= -1f;
				base.transform.localScale = localScale2;
				directionflag = false;
			}
			Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			base.transform.rotation = rotation;
		}
	}

	private void OnCollisionEnter(Collision collision)
	{
		if (!hasBite && Random.Range(0, 100) < 10 && collision.gameObject.tag == "BodyPart")
		{
			if (collision.gameObject.name == "head")
			{
				GameObject gameObject = GameController.instance.currentBossRef.head.gameObject;
				if (gameObject != null && (gameObject.GetComponent<FixedJoint>() == null || gameObject.gameObject.GetComponent<FixedJoint>().connectedBody == null))
				{
					GHSpriteAnimationScript component = GetComponent<GHSpriteAnimationScript>();
					component.isAnimating = false;
					tk2dSprite component2 = GetComponent<tk2dSprite>();
					int spriteIdByName = component2.GetSpriteIdByName("marioplant_head3");
					component2.spriteId = spriteIdByName;
					Vector3 position = base.transform.position;
					position.z = gameObject.gameObject.transform.position.z;
					gameObject.gameObject.transform.position = position;
					Quaternion quaternion = Quaternion.AngleAxis(180f, Vector3.forward);
					gameObject.gameObject.transform.rotation = base.transform.rotation * quaternion;
					if (gameObject.GetComponent<FixedJoint>() == null)
					{
						gameObject.gameObject.AddComponent(typeof(FixedJoint));
					}
					gameObject.gameObject.GetComponent<FixedJoint>().connectedBody = base.rigidbody;
					jointReference = gameObject.gameObject.GetComponent<FixedJoint>();
					hasBite = true;
					hasBitten = true;
					bodyPartBitten = 1;
					biteTimeStamp = Time.time;
				}
			}
			if (collision.gameObject.name == "leftFoot")
			{
				GameObject gameObject2 = GameController.instance.currentBossRef.leftFoot.gameObject;
				if (gameObject2 != null && (gameObject2.gameObject.GetComponent<FixedJoint>() == null || gameObject2.gameObject.GetComponent<FixedJoint>().connectedBody == null))
				{
					GHSpriteAnimationScript component3 = GetComponent<GHSpriteAnimationScript>();
					component3.isAnimating = false;
					tk2dSprite component4 = GetComponent<tk2dSprite>();
					int spriteIdByName2 = component4.GetSpriteIdByName("marioplant_head2");
					component4.spriteId = spriteIdByName2;
					Vector3 position2 = base.transform.position;
					position2.z = GameController.instance.currentBossRef.leftFoot.gameObject.transform.position.z;
					position2.y += 0.3f;
					gameObject2.gameObject.transform.position = position2;
					Quaternion quaternion2 = Quaternion.AngleAxis(90f, Vector3.forward);
					gameObject2.gameObject.transform.rotation = base.transform.rotation * quaternion2;
					if (gameObject2.GetComponent<FixedJoint>() == null)
					{
						gameObject2.gameObject.AddComponent(typeof(FixedJoint));
					}
					gameObject2.gameObject.GetComponent<FixedJoint>().connectedBody = base.rigidbody;
					jointReference = gameObject2.gameObject.GetComponent<FixedJoint>();
					hasBite = true;
					hasBitten = true;
					bodyPartBitten = 2;
					biteTimeStamp = Time.time;
				}
			}
			if (collision.gameObject.name == "rightFoot")
			{
				GameObject gameObject3 = GameController.instance.currentBossRef.rightFoot.gameObject;
				if (gameObject3 != null && (gameObject3.gameObject.GetComponent<FixedJoint>() == null || gameObject3.gameObject.GetComponent<FixedJoint>().connectedBody == null))
				{
					GHSpriteAnimationScript component5 = GetComponent<GHSpriteAnimationScript>();
					component5.isAnimating = false;
					tk2dSprite component6 = GetComponent<tk2dSprite>();
					int spriteIdByName3 = component6.GetSpriteIdByName("marioplant_head2");
					component6.spriteId = spriteIdByName3;
					Vector3 position3 = base.transform.position;
					position3.z = gameObject3.gameObject.transform.position.z;
					position3.y += 0.3f;
					gameObject3.gameObject.transform.position = position3;
					Quaternion quaternion3 = Quaternion.AngleAxis(90f, Vector3.forward);
					gameObject3.gameObject.transform.rotation = base.transform.rotation * quaternion3;
					if (gameObject3.GetComponent<FixedJoint>() == null)
					{
						gameObject3.gameObject.AddComponent(typeof(FixedJoint));
					}
					gameObject3.gameObject.GetComponent<FixedJoint>().connectedBody = base.rigidbody;
					jointReference = gameObject3.gameObject.GetComponent<FixedJoint>();
					hasBite = true;
					hasBitten = true;
					bodyPartBitten = 3;
					biteTimeStamp = Time.time;
				}
			}
			if (collision.gameObject.name == "leftHand")
			{
				GameObject gameObject4 = GameController.instance.currentBossRef.leftHand.gameObject;
				if (gameObject4 != null && (gameObject4.gameObject.GetComponent<FixedJoint>() == null || gameObject4.gameObject.GetComponent<FixedJoint>().connectedBody == null))
				{
					GHSpriteAnimationScript component7 = GetComponent<GHSpriteAnimationScript>();
					component7.isAnimating = false;
					tk2dSprite component8 = GetComponent<tk2dSprite>();
					int spriteIdByName4 = component8.GetSpriteIdByName("marioplant_head2");
					component8.spriteId = spriteIdByName4;
					Vector3 position4 = base.transform.position;
					position4.z = gameObject4.gameObject.transform.position.z;
					position4.y += 0.3f;
					gameObject4.gameObject.transform.position = position4;
					Quaternion quaternion4 = Quaternion.AngleAxis(90f, Vector3.forward);
					gameObject4.gameObject.transform.rotation = base.transform.rotation * quaternion4;
					if (gameObject4.GetComponent<FixedJoint>() == null)
					{
						gameObject4.gameObject.AddComponent(typeof(FixedJoint));
					}
					gameObject4.gameObject.GetComponent<FixedJoint>().connectedBody = base.rigidbody;
					jointReference = gameObject4.gameObject.GetComponent<FixedJoint>();
					hasBite = true;
					hasBitten = true;
					bodyPartBitten = 4;
					biteTimeStamp = Time.time;
				}
			}
			if (collision.gameObject.name == "rightHand")
			{
				GameObject gameObject5 = GameController.instance.currentBossRef.rightHand.gameObject;
				if (gameObject5 != null && (gameObject5.gameObject.GetComponent<FixedJoint>() == null || gameObject5.gameObject.GetComponent<FixedJoint>().connectedBody == null))
				{
					GHSpriteAnimationScript component9 = GetComponent<GHSpriteAnimationScript>();
					component9.isAnimating = false;
					tk2dSprite component10 = GetComponent<tk2dSprite>();
					int spriteIdByName5 = component10.GetSpriteIdByName("marioplant_head2");
					component10.spriteId = spriteIdByName5;
					Vector3 position5 = base.transform.position;
					position5.z = gameObject5.gameObject.transform.position.z;
					position5.y += 0.3f;
					gameObject5.gameObject.transform.position = position5;
					Quaternion quaternion5 = Quaternion.AngleAxis(90f, Vector3.forward);
					gameObject5.gameObject.transform.rotation = base.transform.rotation * quaternion5;
					if (gameObject5.GetComponent<FixedJoint>() == null)
					{
						gameObject5.gameObject.AddComponent(typeof(FixedJoint));
					}
					gameObject5.gameObject.GetComponent<FixedJoint>().connectedBody = base.rigidbody;
					jointReference = gameObject5.gameObject.GetComponent<FixedJoint>();
					hasBite = true;
					hasBitten = true;
					bodyPartBitten = 5;
					biteTimeStamp = Time.time;
				}
			}
		}
		if (hasBite)
		{
			GetComponent<AudioRepeat>().volume = 0f;
		}
	}

	public void detatchBoss()
	{
		FixedJoint obj = jointReference;
		jointReference = null;
		Object.Destroy(obj);
	}

	private void onDestroy()
	{
		detatchBoss();
		MonoBehaviour.print("destroy activated");
	}

	private void onDisable()
	{
		detatchBoss();
	}
}
