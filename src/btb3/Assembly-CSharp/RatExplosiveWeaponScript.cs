using System.Collections;
using UnityEngine;

public class RatExplosiveWeaponScript : GrenadeWeaponScript
{
	public bool homingEnabled;

	public float homingForce = 100f;

	public float homingMaximumSpeed = 2f;

	public float homingRotateSpeed = 500f;

	public float turnCoolDown = 0.2f;

	protected bool canTurn = true;

	protected bool grounded;

	protected BossScript boss;

	public float beepTime = 0.2f;

	public AudioClip bombBeep;

	public float AnimationRate = 1f;

	public bool isAnimating = true;

	public int minframe;

	public int maxframe;

	public string spriteName = string.Empty;

	public bool isEndOfAnimation;

	public bool isLooping = true;

	private tk2dSprite mySprite;

	public int currentFrame;

	private float spriteTimer;

	protected override void Start()
	{
		base.Start();
		boss = PlayScene.instance.GetBoss();
		mySprite = GetComponent<tk2dSprite>();
		currentFrame = minframe;
	}

	public void SetFrame(int i)
	{
		int spriteIdByName = mySprite.GetSpriteIdByName(spriteName + i);
		mySprite.spriteId = spriteIdByName;
	}

	protected override void Update()
	{
		if (boss == null)
		{
			PlayScene.instance.GetBoss();
		}
		if (boss == null)
		{
			return;
		}
		float num = PlayScene.instance.getStageFloorY() - theTransform.position.y;
		if (num > -0.15f)
		{
			homingEnabled = true;
		}
		else
		{
			homingEnabled = false;
		}
		if (homingEnabled && base.gameObject.GetComponent<Rigidbody>() != null)
		{
			float num2 = homingForce * Time.deltaTime;
			Vector3 vector = boss.body.transform.position - base.gameObject.transform.position;
			vector.y = 0f;
			if (canTurn && ((vector.x < 0f && theTransform.localScale.x != -1f) || (vector.x > 0f && theTransform.localScale.x != 1f)))
			{
				GHTool.ScaleBy(base.gameObject, new Vector3(-1f, 1f, 1f), 0f);
				canTurn = false;
				StartCoroutine(enableTurning());
			}
			base.gameObject.GetComponent<Rigidbody>().AddForce(vector.normalized * num2, ForceMode.Acceleration);
			if (base.gameObject.GetComponent<Rigidbody>().velocity != Vector3.zero)
			{
				Quaternion quaternion = Quaternion.LookRotation(base.gameObject.GetComponent<Rigidbody>().velocity, new Vector3(0f, 0f, -1f));
				quaternion.x = 0f;
				quaternion.y = 0f;
				quaternion = Quaternion.identity;
				base.gameObject.transform.rotation = Quaternion.Slerp(base.gameObject.transform.rotation, quaternion, Time.deltaTime * homingRotateSpeed);
			}
			if (base.gameObject.GetComponent<Rigidbody>().velocity.magnitude > homingMaximumSpeed)
			{
				base.gameObject.GetComponent<Rigidbody>().velocity = base.gameObject.GetComponent<Rigidbody>().velocity.normalized * homingMaximumSpeed;
			}
		}
		if (!isAnimating)
		{
			return;
		}
		if (spriteTimer < AnimationRate)
		{
			spriteTimer += Time.deltaTime;
			return;
		}
		spriteTimer = 0f;
		if (currentFrame < maxframe + 1)
		{
			int spriteIdByName = mySprite.GetSpriteIdByName(spriteName + currentFrame);
			mySprite.spriteId = spriteIdByName;
			currentFrame++;
		}
		else if (isLooping)
		{
			currentFrame = minframe;
			int spriteIdByName2 = mySprite.GetSpriteIdByName(spriteName + currentFrame);
			mySprite.spriteId = spriteIdByName2;
			currentFrame++;
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			StartCoroutine("BeepAndExplode");
		}
	}

	protected IEnumerator enableTurning()
	{
		yield return new WaitForSeconds(turnCoolDown);
		canTurn = true;
	}

	protected IEnumerator BeepAndExplode()
	{
		SoundManager.instance.PlaySound(bombBeep, base.transform.position);
		yield return new WaitForSeconds(beepTime);
		DoExplosion(base.gameObject.transform.position);
	}
}
