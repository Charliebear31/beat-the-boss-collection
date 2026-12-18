using System.Collections;
using UnityEngine;

public class DragonScript : WeaponScript
{
	public float flyTime = 20f;

	private float totalFlyTime;

	private bool flyRight;

	private Vector3 startPosition = new Vector3(0f, 0f, 0f);

	public GameObject dragonFirePS;

	public GameObject dragonIcePS;

	private GameObject dragonFireGO;

	private ParticleEmitter[] flames;

	private bool blowingFlames;

	public Transform mouth;

	public Transform bossHead;

	public GameObject head;

	public GameObject jaw;

	private Vector3 headTowards = Vector3.zero;

	public GameObject dragonBullet;

	public float bulletVelocity;

	public float bulletRate;

	public GameObject eatingPS;

	public GameObject eatingPSRR;

	private AudioRepeatScript ars;

	public AudioClip dragonRoar;

	private FixedJoint MouthToHeadJoint;

	private bool eating;

	private bool closingJaw;

	public AudioClip eatingSound;

	public AudioClip gulpSound;

	private WoundID woundType;

	protected override void Start()
	{
		eating = false;
		if (base.weaponLevelInInt != 0)
		{
			flyTime *= 1.5f;
		}
		totalFlyTime = flyTime;
		destroyTime = totalFlyTime + 1f;
		base.Start();
		if (Random.value > 0.5f)
		{
			flyRight = false;
		}
		else
		{
			flyRight = true;
		}
		MonoBehaviour.print(base.weaponLevelInInt);
		if (base.weaponLevelInInt == 0)
		{
			dragonFireGO = PlayScene.instance.InstantiateManagedGO(dragonFirePS, mouth.position, Quaternion.identity);
			blowingFlames = true;
			woundType = WoundID.Burn;
		}
		else if ((double)Random.value > 0.3)
		{
			dragonFireGO = PlayScene.instance.InstantiateManagedGO(dragonFirePS, mouth.position, Quaternion.identity);
			blowingFlames = true;
			woundType = WoundID.Burn;
		}
		else
		{
			dragonFireGO = PlayScene.instance.InstantiateManagedGO(dragonIcePS, mouth.position, Quaternion.identity);
			blowingFlames = false;
			woundType = WoundID.Freeze;
		}
		dragonFireGO.transform.parent = mouth;
		if (!flyRight)
		{
			mouth.transform.localScale = new Vector3(-1f, 1f, 1f);
		}
		flames = dragonFireGO.GetComponentsInChildren<ParticleEmitter>();
		TurnFlames(on: false);
		ars = GetComponent<AudioRepeatScript>();
		ars.StopLoop();
		if (flyRight)
		{
			startPosition = new Vector3(-2.33f, 1f, -0.75f);
		}
		else
		{
			startPosition = new Vector3(2.33f, 1f, -0.75f);
			Vector3 localScale = base.transform.localScale;
			localScale.x *= -1f;
			base.transform.localScale = localScale;
		}
		base.transform.position = startPosition;
		base.transform.rotation = Quaternion.identity;
		FixTweenerLocations();
		MoveDragonAcrossScreen();
		GHTool.PlaySound(dragonRoar, base.transform.position);
	}

	protected override void Update()
	{
		base.Update();
		flyTime -= Time.deltaTime;
		if (eating)
		{
			Vector3 position = head.transform.position;
			position.y -= 1f;
			headTowards = position;
		}
		Vector3 forward = headTowards - head.transform.position;
		Quaternion rotation;
		if (!flyRight)
		{
			Vector3 localScale = base.transform.localScale;
			localScale.x *= -1f;
			base.transform.localScale = localScale;
			forward.x *= -1f;
			rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			head.transform.rotation = rotation;
			if (eating)
			{
				Quaternion rotation2 = jaw.transform.rotation;
				Vector3 eulerAngles = jaw.transform.rotation.eulerAngles;
				if (closingJaw)
				{
					if (jaw.transform.rotation.eulerAngles.z <= 350f)
					{
						eulerAngles.z += 2f;
					}
					else
					{
						closingJaw = false;
						if (GameModel.IsRatedR())
						{
							PlayScene.instance.InstantiateManagedGO(eatingPSRR, mouth.position, Quaternion.identity).transform.parent = mouth;
						}
						else
						{
							PlayScene.instance.InstantiateManagedGO(eatingPS, mouth.position, Quaternion.identity).transform.parent = mouth;
						}
						GHTool.PlaySound(eatingSound, mouth.position);
					}
				}
				else if (jaw.transform.rotation.eulerAngles.z >= 301f)
				{
					eulerAngles.z -= 2f;
				}
				else
				{
					closingJaw = true;
				}
				rotation2.eulerAngles = eulerAngles;
				jaw.transform.rotation = rotation2;
			}
			forward.x *= -1f;
			rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			dragonFireGO.transform.rotation = rotation;
			localScale.x *= -1f;
			base.transform.localScale = localScale;
			return;
		}
		if (eating)
		{
			Quaternion rotation3 = jaw.transform.rotation;
			Vector3 eulerAngles2 = jaw.transform.rotation.eulerAngles;
			if (closingJaw)
			{
				if (jaw.transform.rotation.eulerAngles.z <= 350f)
				{
					eulerAngles2.z += 2f;
				}
				else
				{
					closingJaw = false;
					if (GameModel.IsRatedR())
					{
						PlayScene.instance.InstantiateManagedGO(eatingPSRR, mouth.position, Quaternion.identity).transform.parent = mouth;
					}
					else
					{
						PlayScene.instance.InstantiateManagedGO(eatingPS, mouth.position, Quaternion.identity).transform.parent = mouth;
					}
					GHTool.PlaySound(eatingSound, mouth.position);
				}
			}
			else if (jaw.transform.rotation.eulerAngles.z >= 301f)
			{
				eulerAngles2.z -= 2f;
			}
			else
			{
				closingJaw = true;
			}
			rotation3.eulerAngles = eulerAngles2;
			jaw.transform.rotation = rotation3;
		}
		rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		head.transform.rotation = rotation;
	}

	public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (eating)
		{
			return;
		}
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			TurnFlames(on: true);
			ars.StartLoop();
			StartCoroutine("FireBullet");
			break;
		case TouchType.OnMoved:
		{
			Vector3 vector = iEndedPos;
			if (!flames[0].emit)
			{
				TurnFlames(on: true);
				StartCoroutine("FireBullet");
				ars.StartLoop();
			}
			if (flyRight)
			{
				if (vector.x < head.transform.position.x)
				{
					vector.x = head.transform.position.x;
				}
			}
			else if (vector.x > head.transform.position.x)
			{
				vector.x = head.transform.position.x;
			}
			if (vector.y > head.transform.position.y)
			{
				vector.y = head.transform.position.y;
			}
			headTowards = vector;
			break;
		}
		case TouchType.OnEnded:
			TurnFlames(on: false);
			ars.StopLoop();
			StopCoroutine("FireBullet");
			if (flyRight)
			{
				headTowards = iTweenPath.GetPath("DragonFlyPathRight")[9];
			}
			else
			{
				headTowards = iTweenPath.GetPath("DragonFlyPathLeft")[9];
			}
			break;
		}
	}

	protected void FixTweenerLocations()
	{
		string empty = string.Empty;
		empty = ((!flyRight) ? "DragonFlyPathLeft" : "DragonFlyPathRight");
		Vector3[] path = iTweenPath.GetPath(empty);
		Vector3 vector = Vector3.zero;
		for (int i = 0; i < path.Length; i++)
		{
			if (i == 0)
			{
				vector = path[0] - startPosition;
				ref Vector3 reference = ref path[0];
				reference = startPosition;
			}
			else
			{
				ref Vector3 reference2 = ref path[i];
				reference2 = path[i] - vector;
			}
			iTweenPath.paths[empty.ToLower()].nodes[i] = path[i];
		}
	}

	protected void MoveDragonAcrossScreen()
	{
		string empty = string.Empty;
		empty = ((!flyRight) ? "DragonFlyPathLeft" : "DragonFlyPathRight");
		iTween.MoveTo(base.gameObject, iTween.Hash("path", iTweenPath.GetPath(empty), "time", totalFlyTime, "easetype", iTween.EaseType.linear));
	}

	public void TurnFlames(bool on)
	{
		for (int i = 0; i < flames.Length; i++)
		{
			flames[i].emit = on;
		}
	}

	protected void OnTriggerEnter(Collider iCollider)
	{
		if (!PlayScene.instance.GetCurrentBoss().isFruitNinjaKill && !PlayScene.instance.GetCurrentBoss().IsBossDead() && iCollider.gameObject.tag == GHConst.TAG_BODY_PART && MouthToHeadJoint == null && flyTime > totalFlyTime / 2f)
		{
			eating = true;
			closingJaw = true;
			TurnFlames(on: false);
			ars.StopLoop();
			StopCoroutine("FireBullet");
			Vector3 position = bossHead.position;
			position.z = PlayScene.instance.GetBossHeadTransform().position.z;
			PlayScene.instance.GetBossHeadTransform().position = position;
			Quaternion rotation = head.transform.rotation;
			Vector3 eulerAngles = rotation.eulerAngles;
			if (!flyRight)
			{
				eulerAngles *= -1f;
				rotation.eulerAngles = eulerAngles;
				head.transform.rotation = rotation;
				MouthToHeadJoint = head.AddComponent<FixedJoint>();
				MouthToHeadJoint.connectedBody = PlayScene.instance.GetBossHeadTransform().gameObject.GetComponent<Rigidbody>();
				eulerAngles *= -1f;
				rotation.eulerAngles = eulerAngles;
				head.transform.rotation = rotation;
			}
			else
			{
				MouthToHeadJoint = head.AddComponent<FixedJoint>();
				MouthToHeadJoint.connectedBody = PlayScene.instance.GetBossHeadTransform().gameObject.GetComponent<Rigidbody>();
			}
			PlayScene.instance.GetBossHeadTransform().localScale = Vector3.one * 0.3f;
			float num = flyTime - totalFlyTime / 10f * 3f;
			if (GameModel.IsRatedR())
			{
				PlayScene.instance.GetCurrentBoss().SeverBossHeadOffScreen(5f + num);
			}
			StartCoroutine(ReleaseBoss(num));
		}
	}

	protected IEnumerator ReleaseBoss(float time)
	{
		yield return new WaitForSeconds(time);
		if (eating && MouthToHeadJoint != null)
		{
			MouthToHeadJoint.breakForce = 0.01f;
			PlayScene.instance.GetBossHeadTransform().localScale = Vector3.one;
		}
		eating = false;
	}

	protected IEnumerator breakFixedJoint(float time)
	{
		yield return new WaitForSeconds(time);
		if (MouthToHeadJoint != null)
		{
			MouthToHeadJoint.breakForce = 0.01f;
		}
		PlayScene.instance.GetBossHeadTransform().localScale = Vector3.one;
	}

	protected IEnumerator FireBullet()
	{
		yield return new WaitForSeconds(0.5f);
		while (true)
		{
			Vector3 aimPosition = headTowards - head.transform.position;
			GameObject newMissile = WeaponManagerHandler.InstantiateWeapon(dragonBullet);
			newMissile.GetComponent<WeaponScript>().InitWeaponScript(mouth.position, base.weaponLevelInInt);
			newMissile.rigidbody.AddForce(aimPosition.normalized * bulletVelocity, ForceMode.Acceleration);
			newMissile.GetComponent<DragonBulletScript>().pushRight = flyRight;
			newMissile.GetComponent<DragonBulletScript>().psRemain = blowingFlames;
			newMissile.GetComponent<DragonBulletScript>().woundType = woundType;
			yield return new WaitForSeconds(bulletRate);
		}
	}

	public override void DestroyWeapon()
	{
		MonoBehaviour.print("flyTime" + flyTime);
		if (!(flyTime > 0f))
		{
			base.DestroyWeapon();
		}
	}

	protected override void OnDestroy()
	{
		MonoBehaviour.print("flyTime" + flyTime);
		if (flyTime > 0f)
		{
			return;
		}
		if (MouthToHeadJoint != null)
		{
			PlayScene.instance.GetBossHeadTransform().localScale = Vector3.one;
			tk2dSprite[] componentsInChildren = PlayScene.instance.GetBossHeadTransform().gameObject.GetComponentsInChildren<tk2dSprite>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				Color color = componentsInChildren[i].color;
				color.a = 1f;
				componentsInChildren[i].color = color;
			}
		}
		base.OnDestroy();
	}
}
