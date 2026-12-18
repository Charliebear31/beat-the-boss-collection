using System.Collections;
using UnityEngine;

public class MosquitoWeaponScript : VirusWeaponScript
{
	public GameObject wingLeft;

	public GameObject wingRight;

	public GameObject suckBall;

	public GameObject mosquitoBody;

	public GameObject mosquitoBodyRed;

	public GameObject explodeBloodPS;

	public Transform suckBallEnd;

	public int numSuck = 5;

	public float rotateAngle = 60f;

	public float flapTime = 0.1f;

	public float ballMoveTime = 0.15f;

	public float explodeChance = 0.1f;

	public float growScaleExplodeX = 2f;

	public float growScaleExplodeY = 2f;

	public string newHeadSprite = "MosquitoHeadSucking";

	protected Vector3 ballStartScale = Vector3.zero;

	protected Vector3 ballEndScale = new Vector3(1f, 1f, 1f);

	protected Vector3 ballStartLoc = Vector3.zero;

	protected Vector3 ballEndLoc = Vector3.zero;

	protected bool sucking;

	protected bool flipped;

	public float startAlpha;

	protected float currentAlpha;

	protected float maxAlpha = 1f;

	protected float alphaTime = 2f;

	protected tk2dSprite redBodySprite;

	protected override void Start()
	{
		base.Start();
		StartCoroutine("DelayWingsDown", 0.1f);
		if (suckBall != null)
		{
			ballStartLoc = suckBall.transform.localPosition;
		}
		if (suckBallEnd != null)
		{
			ballEndLoc = suckBallEnd.localPosition;
		}
		alphaTime = (float)numSuck * ballMoveTime;
	}

	protected override void FixedUpdate()
	{
		if (!sucking)
		{
			base.FixedUpdate();
			float z = theTransform.rotation.eulerAngles.z;
			if (z > 180f && z < 360f)
			{
				if (!flipped)
				{
					GHTool.ScaleTo(base.gameObject, new Vector3(-1f, 1f, 1f), 0f);
					flipped = true;
				}
			}
			else if (flipped)
			{
				GHTool.ScaleTo(base.gameObject, new Vector3(1f, 1f, 1f), 0f);
				flipped = false;
			}
		}
		else if (redBodySprite != null)
		{
			float num = Time.deltaTime / alphaTime;
			currentAlpha += num;
			Color color = redBodySprite.color;
			color.a = currentAlpha;
			redBodySprite.color = color;
		}
	}

	protected virtual void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollided && !isWandering)
		{
			SendBossDamage(iCollider);
			StartCoroutine("SuckBlood");
			hasCollided = true;
			AudioRepeatScript component = base.gameObject.GetComponent<AudioRepeatScript>();
			if (component != null)
			{
				component.StopLoop();
				component.enabled = false;
			}
			if (boss != null)
			{
				boss.AttachToBoss(base.gameObject, iCollider.gameObject);
				Object.Destroy(GetComponent<Rigidbody>());
			}
		}
	}

	protected virtual IEnumerator SuckBlood()
	{
		sucking = true;
		if (mosquitoBody != null)
		{
			mosquitoBody.SetActive(value: true);
			SoundManager.instance.PlaySound(collideBossSounds);
			GHTool.ScaleTo(mosquitoBody, new Vector3(growScaleExplodeX, growScaleExplodeY, 1f), (float)numSuck * ballMoveTime);
			destroyPSPrefab = explodeBloodPS;
		}
		if (mosquitoBodyRed != null)
		{
			mosquitoBodyRed.SetActive(value: true);
			redBodySprite = mosquitoBodyRed.GetComponent<tk2dSprite>();
			currentAlpha = startAlpha;
		}
		tk2dSprite mySprite = GetComponent<tk2dSprite>();
		int newSpriteID = mySprite.GetSpriteIdByName(newHeadSprite);
		if (newSpriteID != 0)
		{
			mySprite.spriteId = newSpriteID;
		}
		if (suckBall != null)
		{
			suckBall.SetActive(value: true);
			for (int i = 0; i < numSuck; i++)
			{
				if (i % 2 == 0)
				{
					SoundManager.instance.PlaySound(collideBossSounds);
				}
				GHTool.Move(suckBall, ballStartLoc, ballEndLoc, ballMoveTime);
				GHTool.Scale(suckBall, ballStartScale, ballEndScale, ballMoveTime);
				yield return new WaitForSeconds(ballMoveTime);
			}
		}
		else
		{
			yield return new WaitForSeconds((float)numSuck * ballMoveTime);
		}
		DestroyWeapon();
	}

	private IEnumerator DelayWingsDown(float sleep)
	{
		if (wingLeft != null && wingRight != null)
		{
			yield return new WaitForSeconds(sleep);
			Vector3 LeftWingAngle = new Vector3(0f, 0f, rotateAngle);
			Vector3 RightWingAngle = new Vector3(0f, 0f, 0f - rotateAngle);
			Quaternion LocRot = Quaternion.identity;
			LocRot.eulerAngles = RightWingAngle;
			GHTool.RotateTo(wingRight, LocRot.eulerAngles, flapTime);
			LocRot.eulerAngles = LeftWingAngle;
			GHTool.RotateTo(wingLeft, LocRot.eulerAngles, flapTime);
			StartCoroutine("DelayWingsUp", flapTime);
		}
	}

	private IEnumerator DelayWingsUp(float sleep)
	{
		if (wingLeft != null && wingRight != null && !sucking)
		{
			yield return new WaitForSeconds(sleep);
			Vector3 LeftWingAngle = new Vector3(0f, 0f, 0f);
			Vector3 RightWingAngle = new Vector3(0f, 0f, 0f);
			Quaternion LocRot = Quaternion.identity;
			LocRot.eulerAngles = RightWingAngle;
			GHTool.RotateTo(wingRight, LocRot.eulerAngles, flapTime);
			LocRot.eulerAngles = LeftWingAngle;
			GHTool.RotateTo(wingLeft, LocRot.eulerAngles, flapTime);
			StartCoroutine("DelayWingsDown", flapTime);
		}
	}
}
