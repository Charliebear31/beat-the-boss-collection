using UnityEngine;

public class NewYorkTaxiScript : MonoBehaviour
{
	protected bool collidedWithBoss = true;

	public GameObject collisionPS;

	public GameObject Wheel1;

	public GameObject Wheel2;

	public AudioClip[] collisionSound;

	public AudioClip[] carSound;

	public AudioClip[] hornSound;

	protected float flip = 1f;

	protected bool moving;

	protected float moveTimer;

	protected float moveTime = 1f;

	protected Vector3 initPos = Vector3.zero;

	protected Vector3 endPos = Vector3.zero;

	public Transform initTrans;

	public Transform endTrans;

	protected Transform collisionTrans;

	public Transform collisionTransFlipped;

	public Transform collisionTransUnflipped;

	public Vector3 collisionRotation = Vector3.zero;

	protected Vector3 wheel1Position = Vector3.zero;

	protected Vector3 wheel2Position = Vector3.zero;

	protected virtual void OnTriggerEnter(Collider iCollider)
	{
		if (collidedWithBoss || !(iCollider.tag == GHConst.TAG_BODY_PART))
		{
			return;
		}
		Debug.Log("tsxi hit: " + iCollider.gameObject.name);
		collidedWithBoss = true;
		PlayScene.instance.GetBossBodyTransform().GetComponent<Rigidbody>().AddForce(new Vector3(25f * flip, 50f, 0f), ForceMode.VelocityChange);
		PlayScene.instance.GetBossBodyTransform().GetComponent<Rigidbody>().AddTorque(new Vector3(0f, 0f, flip * 1000f), ForceMode.VelocityChange);
		if (collisionPS != null)
		{
			Vector3 euler = collisionRotation;
			euler.y *= flip;
			GameObject gameObject = PlayScene.instance.InstantiateManagedGO(collisionPS, collisionTrans.position, Quaternion.Euler(euler));
			if (gameObject != null)
			{
				gameObject.transform.parent = collisionTrans;
			}
		}
		SoundManager.instance.PlaySound(collisionSound, iCollider.transform.position);
		PlayScene.instance.GetBoss().AttackBoss(20f, 10f, WoundID.Burn, WeaponID.None, iCollider.GetComponent<BodyPart>());
	}

	protected virtual void FlipCab()
	{
		initPos = endTrans.position;
		endPos = initTrans.position;
		flip = -1f;
		collisionTrans = collisionTransFlipped;
		tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
		if (component != null && Wheel1 != null && Wheel2 != null)
		{
			component.FlipX = true;
			Vector3 localPosition = wheel1Position;
			localPosition.x *= flip;
			Wheel1.transform.localPosition = localPosition;
			localPosition = wheel2Position;
			localPosition.x *= flip;
			Wheel2.transform.localPosition = localPosition;
		}
	}

	protected virtual void UnflipCab()
	{
		initPos = initTrans.position;
		endPos = endTrans.position;
		flip = 1f;
		collisionTrans = collisionTransUnflipped;
		tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
		if (component != null && Wheel1 != null && Wheel2 != null)
		{
			component.FlipX = false;
			Vector3 localPosition = wheel1Position;
			localPosition.x *= flip;
			Wheel1.transform.localPosition = localPosition;
			localPosition = wheel2Position;
			localPosition.x *= flip;
			Wheel2.transform.localPosition = localPosition;
		}
	}

	public virtual void MoveTaxi()
	{
		if (initTrans != null && endTrans != null)
		{
			if (Random.value <= 0.5f)
			{
				UnflipCab();
			}
			else
			{
				FlipCab();
			}
			moving = true;
			collidedWithBoss = false;
			SoundManager.instance.PlaySound(carSound);
			SoundManager.instance.PlaySound(hornSound, base.gameObject.transform.position);
		}
	}

	protected virtual void Start()
	{
		if (Wheel1 != null && Wheel2 != null)
		{
			wheel1Position = Wheel1.transform.localPosition;
			wheel2Position = Wheel2.transform.localPosition;
		}
	}

	protected virtual void Update()
	{
		if (moving)
		{
			moveTimer += Time.deltaTime;
			base.gameObject.transform.position = Vector3.Lerp(initPos, endPos, moveTimer / moveTime);
			if (moveTimer > moveTime)
			{
				moving = false;
				moveTimer = 0f;
			}
		}
	}
}
