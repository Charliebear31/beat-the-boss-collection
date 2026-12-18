using System.Collections;
using UnityEngine;

public class StageTempleScript : StageScript
{
	public GameObject[] fadeWindows;

	public float fadeWindowTime = 3f;

	public StageObjectLWFScript ninjaLWF;

	public GameObject ninjaCollider;

	private bool canClickNinja;

	public GameObject logPrefab;

	public GameObject ragDollPrefab;

	public GameObject ninjaSmokePefab;

	public GameObject ninjaStarPrefab;

	public float ninjaStarForce = 500f;

	public float minNinjaTime = 60f;

	public float maxNinjaTime = 120f;

	public AudioClip[] ragdollSound;

	public Vector3 ninjaRollStart;

	public Vector3 ninjaRollFinish;

	public float ninjaRollTime = 1f;

	private float ninjaRollTimer;

	private bool ninjaStartToFinish = true;

	private Vector3 ninjaCenterPosition = new Vector3(0f, 0.03f, 0f);

	protected override void Start()
	{
		base.Start();
		ninjaLWF.RegisterAnimationCompleteDelegate(AnimationCompleteHandler);
		StartCoroutine(EnterNinja());
		StartCoroutine(FadeWindowsOut());
	}

	protected override void Update()
	{
		base.Update();
		if (ninjaRollTimer > 0f)
		{
			ninjaRollTimer -= Time.deltaTime;
			Vector3 zero = Vector3.zero;
			zero = ((!ninjaStartToFinish) ? Vector3.Lerp(ninjaRollFinish, ninjaRollStart, ninjaRollTimer / ninjaRollTime) : Vector3.Lerp(ninjaRollStart, ninjaRollFinish, ninjaRollTimer / ninjaRollTime));
			ninjaLWF.transform.localPosition = zero;
			ninjaCollider.transform.localPosition = zero;
		}
	}

	private IEnumerator EnterNinja()
	{
		ninjaLWF.gameObject.SetActive(value: false);
		ninjaCollider.gameObject.SetActive(value: false);
		if (ninjaLWF.gameObject.transform.localScale.x < 0f)
		{
			Vector3 localScale = ninjaLWF.gameObject.transform.localScale;
			localScale.x *= -1f;
			ninjaLWF.gameObject.transform.localScale = localScale;
		}
		yield return new WaitForSeconds(Random.Range(minNinjaTime, maxNinjaTime));
		canClickNinja = true;
		ninjaLWF.gameObject.transform.localPosition = ninjaCenterPosition;
		ninjaLWF.gameObject.SetActive(value: true);
		ninjaCollider.gameObject.SetActive(value: true);
		switch (Random.Range(0, 5))
		{
		case 0:
			EnterNinja1();
			break;
		case 1:
			EnterNinja2();
			break;
		case 2:
			EnterNinja3();
			break;
		case 3:
			EnterNinja4();
			break;
		default:
			EnterNinja5();
			break;
		}
	}

	private void EnterNinja1()
	{
		ninjaCollider.transform.localPosition = new Vector3(-1.15f, 0.75f, 0f);
		ninjaLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim0, loop: false);
	}

	private void EnterNinja2()
	{
		ninjaCollider.transform.localPosition = new Vector3(-1.3f, -0.4f, 0f);
		ninjaLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim5, loop: false);
	}

	private void EnterNinja3()
	{
		ninjaCollider.transform.localPosition = new Vector3(-1.3f, -0.4f, 0f);
		ninjaLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim10, loop: false);
	}

	private void EnterNinja4()
	{
		ninjaCollider.transform.localPosition = new Vector3(0.92f, 0.63f, 0f);
		ninjaLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim13, loop: false);
	}

	private void EnterNinja5()
	{
		if (Random.value < 0.5f)
		{
			ninjaLWF.gameObject.transform.localPosition = ninjaRollStart;
			Vector3 localScale = ninjaLWF.gameObject.transform.localScale;
			localScale.x *= -1f;
			ninjaLWF.gameObject.transform.localScale = localScale;
			ninjaStartToFinish = true;
		}
		else
		{
			ninjaLWF.gameObject.transform.localPosition = ninjaRollFinish;
			ninjaStartToFinish = false;
		}
		ninjaRollTimer = ninjaRollTime;
		ninjaLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim16, loop: false);
		EnterNinja();
	}

	protected void AnimationCompleteHandler(GameObject gameObject, StageObjectLWFSprite.Animations currentAnimation)
	{
		if (!(ninjaLWF != null))
		{
			return;
		}
		switch (currentAnimation)
		{
		case StageObjectLWFSprite.Animations.Anim0:
			CreateAndThrowStar(ninjaCollider.transform.position);
			ninjaLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim1, loop: false);
			break;
		case StageObjectLWFSprite.Animations.Anim1:
			ninjaLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim2, loop: false);
			break;
		case StageObjectLWFSprite.Animations.Anim2:
			CreateAndThrowStar(ninjaCollider.transform.position);
			ninjaLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim3, loop: false);
			break;
		case StageObjectLWFSprite.Animations.Anim3:
			ninjaLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim4, loop: false);
			break;
		case StageObjectLWFSprite.Animations.Anim4:
			StartCoroutine(EnterNinja());
			canClickNinja = false;
			break;
		case StageObjectLWFSprite.Animations.Anim5:
			CreateAndThrowStar(ninjaCollider.transform.position);
			ninjaLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim6, loop: false);
			break;
		case StageObjectLWFSprite.Animations.Anim6:
			ninjaLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim7, loop: false);
			break;
		case StageObjectLWFSprite.Animations.Anim7:
			CreateAndThrowStar(ninjaCollider.transform.position);
			ninjaLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim8, loop: false);
			break;
		case StageObjectLWFSprite.Animations.Anim8:
			ninjaLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim9, loop: false);
			break;
		case StageObjectLWFSprite.Animations.Anim9:
			StartCoroutine(EnterNinja());
			canClickNinja = false;
			break;
		case StageObjectLWFSprite.Animations.Anim10:
			ninjaLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim11, loop: false);
			break;
		case StageObjectLWFSprite.Animations.Anim11:
			ninjaLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim12, loop: false);
			break;
		case StageObjectLWFSprite.Animations.Anim12:
			StartCoroutine(EnterNinja());
			canClickNinja = false;
			break;
		case StageObjectLWFSprite.Animations.Anim13:
			ninjaLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim14, loop: false);
			break;
		case StageObjectLWFSprite.Animations.Anim14:
			ninjaLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim15, loop: false);
			break;
		case StageObjectLWFSprite.Animations.Anim15:
			StartCoroutine(EnterNinja());
			canClickNinja = false;
			break;
		case StageObjectLWFSprite.Animations.Anim16:
			if (ninjaRollTimer > 0f)
			{
				ninjaLWF.PlayAnimation(StageObjectLWFSprite.Animations.Anim16, loop: false);
				break;
			}
			StartCoroutine(EnterNinja());
			canClickNinja = false;
			break;
		}
	}

	public void NinjaClicked()
	{
		if (!canClickNinja)
		{
			return;
		}
		canClickNinja = false;
		StageObjectLWFSprite.Animations currentAnimation = ninjaLWF.currentAnimation;
		if (currentAnimation != StageObjectLWFSprite.Animations.None)
		{
			ninjaLWF.StopAnimation();
			ninjaLWF.gameObject.SetActive(value: false);
			float value = Random.value;
			if (value <= 0.33f)
			{
				TurnToLog(ninjaCollider.transform.position);
			}
			else if (value <= 0.67f)
			{
				TurnToRagdoll(ninjaCollider.transform.position, currentAnimation);
			}
			else
			{
				SoundManager.instance.PlaySound(ragdollSound, ninjaCollider.transform.position);
			}
			StartCoroutine(EnterNinja());
			AddNinjaSmoke(ninjaCollider.transform.position);
		}
	}

	protected virtual void TurnToLog(Vector3 ninjaPosition)
	{
		GameObject gameObject = Object.Instantiate(logPrefab);
		WeaponScript component = gameObject.GetComponent<WeaponScript>();
		component.InitWeaponScript(ninjaPosition, 0);
		Vector3 down = Vector3.down;
		Vector3 vector = down;
		component.GetComponent<Rigidbody>().AddForce(vector.normalized, ForceMode.Acceleration);
	}

	protected virtual void TurnToRagdoll(Vector3 ninjaPosition, StageObjectLWFSprite.Animations ninjaAnimation)
	{
		Vector3 vector = ninjaPosition;
		vector.z = -0.48f;
		float num = 0f;
		num = ((ninjaAnimation < StageObjectLWFSprite.Animations.Anim0 || ninjaAnimation > StageObjectLWFSprite.Animations.Anim12) ? 20f : (-20f));
		GameObject gameObject = Object.Instantiate(ragDollPrefab, vector, Quaternion.Euler(new Vector3(0f, 0f, num)));
		SoundManager.instance.PlaySound(ragdollSound, vector);
	}

	protected virtual void AddNinjaSmoke(Vector3 ninjaPosition)
	{
		Vector3 iPosition = ninjaPosition;
		iPosition.z = -0.54f;
		if (ninjaSmokePefab != null)
		{
			PlayScene.instance.InstantiateManagedGO(ninjaSmokePefab, iPosition, Quaternion.identity);
		}
	}

	private void CreateAndThrowStar(Vector3 ninjaPosition)
	{
		WeaponScript weaponScript = null;
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(ninjaStarPrefab);
		if (gameObject != null)
		{
			weaponScript = gameObject.GetComponent<WeaponScript>();
			weaponScript.InitWeaponScript(ninjaPosition, 0);
		}
		if (!(weaponScript == null))
		{
			BossScript boss = PlayScene.instance.GetBoss();
			Vector3 forward = boss.head.gameObject.transform.position - ninjaPosition;
			forward.z = 0f;
			forward.Normalize();
			weaponScript.GetComponent<Rigidbody>().AddForce(forward.normalized * ninjaStarForce, ForceMode.Acceleration);
			Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			weaponScript.transform.rotation = rotation;
		}
	}

	private IEnumerator FadeWindowsOut()
	{
		for (int i = 0; i < fadeWindows.Length; i++)
		{
			GHTool.FadeTo(fadeWindows[i], 0f, fadeWindowTime);
		}
		yield return new WaitForSeconds(fadeWindowTime);
		StartCoroutine(FadeWindowsIn());
	}

	private IEnumerator FadeWindowsIn()
	{
		for (int i = 0; i < fadeWindows.Length; i++)
		{
			GHTool.FadeTo(fadeWindows[i], 1f, fadeWindowTime);
		}
		yield return new WaitForSeconds(fadeWindowTime);
		StartCoroutine(FadeWindowsOut());
	}
}
