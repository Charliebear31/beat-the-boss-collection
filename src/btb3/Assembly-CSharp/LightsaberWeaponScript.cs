using System.Collections;
using UnityEngine;

public class LightsaberWeaponScript : MeleeWeaponScript
{
	public tk2dSprite afterGlowSprite;

	protected bool IsBeingDragged;

	public GameObject BladeScale;

	public GameObject BladeAfterGlow;

	public GameObject ElecEffect;

	public GameObject ElecSwordExp;

	public float grapplRevTime = 1f;

	protected Vector3 lastPos = GHConst.POS_OFF_SCREEN;

	public Color[] Colours;

	public Color[] GlowColor;

	public bool coloursRestrictByLevel;

	public float colourRestrictPercentage = 0.7f;

	protected Color myColor = Color.green;

	protected int colourToSelect;

	public AudioClip[] LigtSaberSwing;

	public AudioClip[] LigtSaberOnPick;

	public AudioClip[] ExpLode;

	protected bool doingSpinAttack;

	public float[] spinAttackChargeTime = new float[2] { 1.5f, 1.3f };

	protected float spinAttackChargeTimer;

	public float maxMoveToCharge = 0.2f;

	protected float GlowCounter;

	public float maxOpacity = 1f;

	public float minOpacity = 0.95f;

	public float duration = 0.5f;

	protected bool isHolding;

	protected bool canPlayExplodeSound = true;

	protected float neutralAngle = 360f;

	protected float lastX;

	protected float velocity;

	protected float MAX_ANGLE = 50f;

	public float MIN_VELOCITY_TO_FLIP = 4f;

	public bool useRotationAction = true;

	protected override void Start()
	{
		base.Start();
		ElecEffect.GetComponent<ParticleSystem>().enableEmission = false;
		Vector3 localScale = BladeScale.transform.localScale;
		localScale.y = 0f;
		BladeScale.transform.localScale = localScale;
		Vector3 localScale2 = BladeAfterGlow.transform.localScale;
		localScale2.y = 0f;
		BladeAfterGlow.transform.localScale = localScale2;
	}

	private IEnumerator StartGlowing()
	{
		yield return new WaitForSeconds(0.001f);
		GHTool.FadeTo(BladeAfterGlow, maxOpacity, 0.0001f);
		yield return new WaitForSeconds(0.01f);
		bool glowToMin = true;
		while (true)
		{
			if (glowToMin)
			{
				GHTool.FadeTo(BladeAfterGlow, minOpacity, duration);
			}
			else
			{
				GHTool.FadeTo(BladeAfterGlow, maxOpacity, duration);
			}
			glowToMin = !glowToMin;
			yield return new WaitForSeconds(duration + 0.0001f);
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		float sqrMagnitude = base.gameObject.GetComponent<Rigidbody>().velocity.sqrMagnitude;
		bool flag = false;
		ContactPoint[] contacts = iCollision.contacts;
		foreach (ContactPoint contactPoint in contacts)
		{
			if (contactPoint.thisCollider.name == "Glow")
			{
				flag = true;
			}
		}
		GameObject gameObject = null;
		if (!hasCollidedBoss && iCollision.gameObject.tag == GHConst.TAG_BODY_PART && sqrMagnitude >= 0f && flag)
		{
			gameObject = ((!GameModel.IsRatedR()) ? explosionPSOnBossPrefab[base.weaponLevelInInt] : explosionPSRROnBossPrefab[base.weaponLevelInInt]);
			bool flag2 = true;
			if (dragScript != null && !dragScript.isBeingDragged)
			{
				flag2 = false;
			}
			SendBossMeleeDamage(iCollision, dragScript.isBeingDragged);
			hasCollidedBoss = true;
			ElecSwordExp.GetComponent<ParticleSystem>().enableEmission = true;
			StartCoroutine("ExpCoolDown");
			StartCoroutine("RunHitCoolDown");
			GameObject gameObject2 = iCollision.gameObject;
			Vector3 vector = iCollision.rigidbody.velocity;
			vector.y = 6f;
			if (!gameObject2.GetComponent<Rigidbody>().isKinematic)
			{
				gameObject2.GetComponent<Rigidbody>().velocity = vector;
			}
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			if (canPlayExplodeSound)
			{
				canPlayExplodeSound = false;
				if (collideBossSounds != null)
				{
					SoundManager.instance.PlaySound(collideBossSounds, base.transform.position);
				}
				StartCoroutine(soundCoolDownTimer());
			}
		}
		else if (sqrMagnitude >= hitWallVelocitySquare && iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			gameObject = explosionPSOnWallPrefab[base.weaponLevelInInt];
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
		}
	}

	protected void OnCollisionStay(Collision iCollision)
	{
		OnCollisionEnter(iCollision);
	}

	protected IEnumerator RunHitCoolDown()
	{
		yield return new WaitForSeconds(0f);
		hasCollidedBoss = false;
	}

	protected IEnumerator ExpCoolDown()
	{
		yield return new WaitForSeconds(0.2f);
		ElecSwordExp.GetComponent<ParticleSystem>().enableEmission = false;
	}

	protected override void Update()
	{
		float f = (velocity = (lastX - base.transform.position.x) / Time.deltaTime);
		if (velocity > MAX_ANGLE)
		{
			velocity = MAX_ANGLE;
		}
		else if (velocity < 0f - MAX_ANGLE)
		{
			velocity = 0f - MAX_ANGLE;
		}
		if (Mathf.Abs(f) > MIN_VELOCITY_TO_FLIP)
		{
			lastX = base.transform.position.x;
			base.transform.Rotate(new Vector3(0f, 0f, 1f), velocity);
		}
		base.Update();
		if (dragger == null)
		{
			MonoBehaviour.print("The Dragger is Null");
		}
		if (dragScript == null)
		{
			MonoBehaviour.print("The DragScript is Null");
		}
		if (IsBeingDragged)
		{
			if (dragScript.isBeingDragged)
			{
				OnDragMoved();
			}
			else
			{
				OnDragEnd();
			}
		}
		else if (dragScript.isBeingDragged)
		{
			OnDragBegin();
		}
	}

	private IEnumerator revUpGrappleEnum(float i)
	{
		Vector3 scaleBlade = BladeScale.transform.localScale;
		scaleBlade.y = i;
		Vector3 afterGlow = BladeAfterGlow.transform.localScale;
		afterGlow.y = i;
		yield return new WaitForSeconds(i * grapplRevTime / 3f);
		BladeScale.transform.localScale = scaleBlade;
		BladeAfterGlow.transform.localScale = afterGlow;
		if (!isHolding)
		{
			OnDragEnd();
		}
	}

	private IEnumerator makeItGlow()
	{
		Color col = afterGlowSprite.color;
		for (float i = 0f; i <= 1f; i += 0.01f)
		{
			col.a = i;
			yield return new WaitForSeconds((i * grapplRevTime + grapplRevTime) / 3f);
			afterGlowSprite.color = col;
		}
	}

	protected virtual void OnDragBegin()
	{
		isHolding = true;
		ElecEffect.GetComponent<ParticleSystem>().enableEmission = true;
		colourToSelect = Random.Range(0, 4);
		BladeAfterGlow.GetComponent<tk2dSprite>().color = Colours[colourToSelect];
		if (LigtSaberOnPick != null)
		{
			SoundManager.instance.PlaySound(LigtSaberOnPick, base.transform.position);
		}
		BladeScale.GetComponent<Collider>().enabled = true;
		IsBeingDragged = true;
		for (float num = 0.3f; num < 1.8f; num += 0.01f)
		{
			StartCoroutine(revUpGrappleEnum(num));
		}
		StartCoroutine(StartGlowing());
		GetComponent<AudioRepeatScript>().StartLoop();
		GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)120;
		GHTool.RotateTo(base.gameObject, Vector3.down, 0.5f);
	}

	protected virtual void OnDragMoved()
	{
	}

	protected virtual void OnDragEnd()
	{
		isHolding = false;
		GetComponent<AudioRepeatScript>().StopLoop();
		ElecEffect.GetComponent<ParticleSystem>().enableEmission = false;
		BladeScale.GetComponent<Collider>().enabled = false;
		Vector3 localScale = BladeScale.transform.localScale;
		IsBeingDragged = false;
		GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)56;
		localScale.y = 0f;
		BladeScale.transform.localScale = localScale;
		Vector3 localScale2 = BladeAfterGlow.transform.localScale;
		localScale2.y = 0f;
		BladeAfterGlow.transform.localScale = localScale2;
		GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)56;
		if (theTransform.rotation.eulerAngles.z <= neutralAngle)
		{
			GetComponent<Rigidbody>().AddTorque(Vector3.forward * 10f);
		}
		else
		{
			GetComponent<Rigidbody>().AddTorque(Vector3.back * 10f);
		}
	}

	private IEnumerator soundCoolDownTimer()
	{
		yield return new WaitForSeconds(0.5f);
		canPlayExplodeSound = true;
	}
}
