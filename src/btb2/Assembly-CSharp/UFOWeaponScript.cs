using System.Collections;
using UnityEngine;

public class UFOWeaponScript : WeaponScript
{
	public UFOTractorBeamScript tractorBeam;

	public GameObject beamPrefab;

	public GameObject blackHolePrefab;

	public GameObject lights;

	public AudioClip electricAttackSound;

	public float DestroyTime = 30f;

	protected BossScript boss;

	private float actionActiveTimer;

	private bool isPlayAction;

	private bool isTractorBeamActive;

	private FixedJoint joint;

	private float idleAutoFireTime = 10f;

	private float idleAutoFireTimer;

	private float startingYPos;

	private float yOffset;

	private float yFrequency = 2f;

	private float startTime;

	private bool canMove;

	protected override void Start()
	{
		base.Start();
		base.transform.parent = PlayScene.instance.mainCamera.transform;
		startingYPos = PlayScene.instance.mainCamera.orthographicSize * 0.7f;
		yOffset = 0.1f;
		theTransform.localPosition = new Vector3(0f, PlayScene.instance.mainCamera.orthographicSize + 0.2f, -0.74f);
		StartCoroutine(runLights());
		StartCoroutine(MoveUFOtoScreen());
		StartCoroutine(DestroyUFOSoon());
		idleAutoFireTimer = idleAutoFireTime;
	}

	protected override void Update()
	{
		base.Update();
		if (boss == null)
		{
			boss = PlayScene.instance.GetCurrentBoss();
		}
		if (boss == null)
		{
			return;
		}
		if (canMove)
		{
			float y = yOffset * Mathf.Sin((Time.time - startTime) * yFrequency) + startingYPos;
			Vector3 to = new Vector3(boss.body.transform.position.x, y, theTransform.position.z);
			theTransform.position = Vector3.Lerp(base.transform.position, to, Time.deltaTime / 2f);
		}
		if (idleAutoFireTimer > 0f)
		{
			idleAutoFireTimer -= Time.deltaTime;
		}
		else
		{
			idleAutoFireTimer = idleAutoFireTime;
			WeaponAction(base.gameObject, base.transform.position, base.transform.position, TouchType.OnBegan);
		}
		if (actionActiveTimer > 0f)
		{
			actionActiveTimer -= Time.deltaTime;
		}
		else if (isPlayAction)
		{
			isPlayAction = false;
			isTractorBeamActive = false;
			if (joint != null)
			{
				Object.Destroy(joint);
			}
			if (tractorBeam != null)
			{
				tractorBeam.DisableTractorBeam();
			}
		}
	}

	public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (isPlayAction || iTouchType != 0 || !canMove)
		{
			return;
		}
		float num = Random.Range(0f, 100f);
		int num2 = 1;
		if (num < 25f)
		{
			num2 = 0;
		}
		else if (base.weaponLevelInInt > 0 && num < 35f)
		{
			num2 = 2;
		}
		switch (num2)
		{
		case 0:
			actionActiveTimer = 10f;
			isTractorBeamActive = true;
			isPlayAction = true;
			if (tractorBeam != null)
			{
				tractorBeam.EnableTractorBeam();
			}
			break;
		case 1:
			actionActiveTimer = 1f;
			isPlayAction = true;
			if (beamPrefab != null)
			{
				GameObject gameObject2 = Object.Instantiate(beamPrefab, base.transform.position, Quaternion.identity) as GameObject;
				if (gameObject2 != null)
				{
					gameObject2.GetComponent<WeaponScript>().InitWeaponScript(base.transform.position, base.weaponLevelInInt);
				}
			}
			break;
		case 2:
			actionActiveTimer = 15f;
			isPlayAction = true;
			if (blackHolePrefab != null)
			{
				GameObject gameObject = Object.Instantiate(blackHolePrefab, base.transform.position, Quaternion.identity) as GameObject;
				if (gameObject != null)
				{
					gameObject.GetComponent<WeaponScript>().InitWeaponScript(base.transform.position, base.weaponLevelInInt);
				}
			}
			break;
		default:
			MonoBehaviour.print("ACTION 3");
			break;
		}
	}

	protected virtual void OnTriggerStay(Collider iCollider)
	{
		if (!isTractorBeamActive || !(iCollider.gameObject.tag == GHConst.TAG_BODY_PART))
		{
			return;
		}
		Collider[] array = Physics.OverlapSphere(base.transform.position, 0.3f);
		bool flag = false;
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if ((bool)collider && collider.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				flag = true;
				break;
			}
		}
		if (flag)
		{
			if (boss == null)
			{
				boss = PlayScene.instance.GetBoss();
			}
			if (!boss.IsBossDead())
			{
				StartCoroutine(AttachToUFO());
				isTractorBeamActive = false;
				actionActiveTimer = 5f;
			}
		}
	}

	protected IEnumerator AttachToUFO()
	{
		float attachTime = 0.5f;
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		GHTool.MoveTo(boss.head.gameObject, new Vector3(theTransform.position.x, theTransform.position.y - 0.15f, boss.head.transform.localPosition.z), attachTime);
		GHTool.RotateTo(boss.head.gameObject, Vector3.zero, attachTime);
		yield return new WaitForSeconds(attachTime);
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		GHTool.StopAnimation(boss.head.gameObject);
		boss.head.transform.localPosition = new Vector3(theTransform.position.x, theTransform.position.y - 0.15f, boss.head.transform.localPosition.z);
		boss.head.transform.rotation = Quaternion.Euler(Vector3.zero);
		joint = base.gameObject.AddComponent<FixedJoint>();
		if (joint != null)
		{
			joint.connectedBody = boss.head.rigidbody;
		}
		if (tractorBeam != null)
		{
			tractorBeam.DisableTractorBeam();
		}
		while (joint != null)
		{
			yield return new WaitForSeconds(0.5f);
			if (boss == null)
			{
				boss = PlayScene.instance.GetBoss();
			}
			SendBossDamage(boss.body);
			PlayScene.instance.GetBoss().PlayElectrifiedAction(iPlayUntilStopped: false);
			if (electricAttackSound != null)
			{
				GHTool.PlaySound(electricAttackSound, base.transform.position);
			}
			if (boss.IsBossDead())
			{
				Object.Destroy(joint);
			}
		}
	}

	protected IEnumerator runLights()
	{
		if (lights != null)
		{
			while (base.gameObject.activeInHierarchy)
			{
				GHTool.FadeTo(lights, 1f, 1f);
				yield return new WaitForSeconds(1.5f);
				GHTool.FadeTo(lights, 0f, 1f);
				yield return new WaitForSeconds(1.5f);
			}
		}
		yield return null;
	}

	protected IEnumerator MoveUFOtoScreen()
	{
		GHTool.MoveBy(base.gameObject, new Vector3(0f, startingYPos - base.transform.position.y, 0f), 1f);
		yield return new WaitForSeconds(1.5f);
		canMove = true;
		startTime = Time.time;
	}

	protected IEnumerator DestroyUFOSoon()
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
}
