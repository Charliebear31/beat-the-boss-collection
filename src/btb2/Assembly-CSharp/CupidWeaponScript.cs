using System.Collections;
using UnityEngine;

public class CupidWeaponScript : WeaponScript
{
	public GameObject armGO;

	public GameObject armImageGO;

	public string armImageLoaded;

	public string armImageUnLoaded;

	public GameObject eyeGO;

	public float maxBlinkTime = 5f;

	public float minBlinkTime = 15f;

	public GameObject arrowGO;

	public Transform arrowSpot;

	protected GameObject arrow;

	protected Vector3 arrowDirection = Vector3.zero;

	public float arrowForce = 1f;

	public float[] attackCoolDown;

	public AudioClip bowShotSound;

	public float DestroyTime = 30f;

	protected bool lookingRight;

	protected BossScript boss;

	protected Transform bossTran;

	protected float startingYPos;

	protected float yOffset;

	protected float yFrequency = 2f;

	protected float startTime;

	protected bool isPlayAction;

	protected bool canMove;

	protected override void Start()
	{
		base.Start();
		SetUpNewArrow();
		base.transform.parent = PlayScene.instance.mainCamera.transform;
		startingYPos = PlayScene.instance.mainCamera.orthographicSize * 0.7f;
		yOffset = 0.1f;
		theTransform.localPosition = new Vector3(0f, PlayScene.instance.mainCamera.orthographicSize + 0.5f, -0.48f);
		float time = Random.Range(minBlinkTime, maxBlinkTime);
		StartCoroutine(Blink(time));
		StartCoroutine(MoveCupidOnScreen());
		StartCoroutine(DestroyCupidSoon());
		MonoBehaviour.print("Auto Fire On");
		StartCoroutine(AutoFire());
	}

	protected override void Update()
	{
		base.Update();
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (!(boss == null))
		{
			if (bossTran == null)
			{
				bossTran = PlayScene.instance.GetBossBodyTransform();
			}
			if (canMove && boss != null)
			{
				float y = yOffset * Mathf.Sin((Time.time - startTime) * yFrequency) + startingYPos - 0.25f;
				Vector3 to = new Vector3(0f - boss.body.transform.position.x, y, theTransform.position.z);
				theTransform.position = Vector3.Lerp(base.transform.position, to, Time.deltaTime / 2f);
			}
			if (lookingRight && base.transform.position.x > bossTran.position.x)
			{
				lookingRight = false;
				Vector3 localScale = base.transform.localScale;
				localScale.x *= -1f;
				base.transform.localScale = localScale;
			}
			else if (!lookingRight && base.transform.position.x < bossTran.position.x)
			{
				lookingRight = true;
				Vector3 localScale2 = base.transform.localScale;
				localScale2.x *= -1f;
				base.transform.localScale = localScale2;
			}
			Vector3 forward = bossTran.position - base.transform.position;
			Quaternion quaternion = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
			if (lookingRight)
			{
				Vector3 localScale3 = base.transform.localScale;
				localScale3.x *= -1f;
				base.transform.localScale = localScale3;
				forward.x *= -1f;
				quaternion = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
				quaternion.x = 0f;
				quaternion.y = 0f;
				armGO.transform.rotation = quaternion;
				localScale3.x *= -1f;
				base.transform.localScale = localScale3;
			}
			quaternion = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
			quaternion.x = 0f;
			quaternion.y = 0f;
			armGO.transform.rotation = quaternion;
		}
	}

	public void SetUpNewArrow()
	{
		GHTool.SwitchImageTo(armImageGO, armImageLoaded);
		arrow = PlayScene.instance.InstantiateManagedGO(arrowGO, arrowSpot.position, Quaternion.identity);
		arrow.GetComponent<WeaponScript>().InitWeaponScript(arrowSpot.position, base.weaponLevelInInt);
		arrow.transform.position = arrowSpot.position;
		arrow.transform.parent = armGO.transform;
		if (arrowDirection != Vector3.zero)
		{
			if (!lookingRight)
			{
				Quaternion rotation = Quaternion.LookRotation(base.transform.position - bossTran.position, new Vector3(0f, 0f, -1f));
				rotation.x = 0f;
				rotation.y = 0f;
				arrow.transform.rotation = rotation;
			}
			else
			{
				Vector3 forward = base.transform.position - bossTran.position;
				forward.x *= -1f;
				Quaternion rotation2 = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
				rotation2.x = 0f;
				rotation2.y = 0f;
				arrow.transform.rotation = rotation2;
				Vector3 localScale = arrow.transform.localScale;
				localScale.x *= -1f;
				arrow.transform.localScale = localScale;
			}
		}
		arrow.rigidbody.isKinematic = true;
	}

	public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (!isPlayAction && iTouchType == TouchType.OnBegan && canMove)
		{
			isPlayAction = true;
			arrow.transform.parent = null;
			GHTool.SwitchImageTo(armImageGO, armImageUnLoaded);
			if (lookingRight)
			{
				arrow.transform.localScale = Vector3.one;
				Quaternion rotation = Quaternion.LookRotation(base.transform.position - bossTran.position, new Vector3(0f, 0f, -1f));
				rotation.x = 0f;
				rotation.y = 0f;
				arrow.transform.rotation = rotation;
			}
			arrowDirection = bossTran.position - base.transform.position;
			if ((bool)arrow && arrow.rigidbody != null)
			{
				arrow.rigidbody.isKinematic = false;
				GHTool.PlaySound(bowShotSound, base.transform.position);
				arrow.rigidbody.AddForce(arrowDirection.normalized * arrowForce, ForceMode.Acceleration);
			}
			StartCoroutine(DrawBow(attackCoolDown[base.weaponLevelInInt]));
		}
	}

	protected IEnumerator Blink(float time)
	{
		yield return new WaitForSeconds(time);
		Vector3 eyePos2 = eyeGO.transform.localPosition;
		eyePos2.z = -0.01f;
		eyeGO.transform.localPosition = eyePos2;
		yield return new WaitForSeconds(0.2f);
		eyePos2 = eyeGO.transform.localPosition;
		eyePos2.z = 0.01f;
		eyeGO.transform.localPosition = eyePos2;
		float blinkTime = Random.Range(minBlinkTime, maxBlinkTime);
		StartCoroutine(Blink(blinkTime));
	}

	protected IEnumerator MoveCupidOnScreen()
	{
		GHTool.MoveBy(base.gameObject, new Vector3(0f, startingYPos - base.transform.position.y - 0.25f, 0f), 1f);
		yield return new WaitForSeconds(1.5f);
		canMove = true;
		startTime = Time.time;
	}

	protected IEnumerator DestroyCupidSoon()
	{
		yield return new WaitForSeconds(DestroyTime);
		canMove = false;
		while (isPlayAction)
		{
			yield return new WaitForSeconds(1f);
		}
		GHTool.MoveBy(base.gameObject, new Vector3(0f, 1f, 0f), 1f);
		yield return new WaitForSeconds(1.5f);
		Object.Destroy(base.gameObject);
	}

	protected IEnumerator DrawBow(float time)
	{
		yield return new WaitForSeconds(time);
		SetUpNewArrow();
		isPlayAction = false;
	}

	protected IEnumerator AutoFire()
	{
		while (true)
		{
			float waitTime = Random.Range(3f, 5f);
			yield return new WaitForSeconds(waitTime);
			StartCoroutine(FireBow());
		}
	}

	protected IEnumerator FireBow()
	{
		MonoBehaviour.print("FireBow");
		if (isPlayAction)
		{
			yield break;
		}
		isPlayAction = true;
		int fireAmount = Random.Range(2, 5);
		for (int i = 0; i < fireAmount; i++)
		{
			arrow.transform.parent = null;
			GHTool.SwitchImageTo(armImageGO, armImageUnLoaded);
			if (lookingRight)
			{
				arrow.transform.localScale = Vector3.one;
				Quaternion rotation = Quaternion.LookRotation(base.transform.position - bossTran.position, new Vector3(0f, 0f, -1f));
				rotation.x = 0f;
				rotation.y = 0f;
				arrow.transform.rotation = rotation;
			}
			arrowDirection = bossTran.position - base.transform.position;
			if ((bool)arrow && arrow.rigidbody != null)
			{
				arrow.rigidbody.isKinematic = false;
				GHTool.PlaySound(bowShotSound, base.transform.position);
				arrow.rigidbody.AddForce(arrowDirection.normalized * arrowForce, ForceMode.Acceleration);
			}
			yield return new WaitForSeconds(0.5f);
			SetUpNewArrow();
			yield return new WaitForSeconds(0.5f);
		}
		isPlayAction = false;
	}
}
