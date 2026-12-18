using System.Collections;
using UnityEngine;

public class PortalWeaponScript : GunWeaponScript
{
	public static int portalCounter;

	public static PortalWeaponScript[] portals = new PortalWeaponScript[2];

	private bool isPortaling;

	public int portalNum;

	private BossScript boss;

	private Vector2 portalCenter;

	public Transform spawnPoint;

	public GameObject portalPSH;

	public GameObject portalPSV;

	private Vector3 hitVel;

	public AudioClip portaling;

	public GameObject psHor;

	public GameObject psVer;

	private bool onWall;

	protected override void Start()
	{
		base.Start();
		psHor.SetActive(value: false);
		psVer.SetActive(value: false);
		base.transform.localScale = Vector3.one * 0.01f;
		StartCoroutine("SizeToOne");
		if (portalCounter == 0)
		{
			portalNum = 1;
		}
		else
		{
			portalNum = 0;
		}
	}

	protected override void Update()
	{
		base.Update();
	}

	protected void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !isPortaling)
		{
			boss = PlayScene.instance.GetCurrentBoss();
			if (!boss.IsBossDead() && portals[0] != null && portals[1] != null && !boss.IsBeingDragged())
			{
				SendBossDamage(iCollider);
				isPortaling = true;
				hitVel = boss.body.rigidbody.velocity;
				GHTool.PlaySound(portaling, base.transform.position);
				GoInToPortal();
			}
		}
	}

	public void GoInToPortal()
	{
		PlayPortalPS();
		StartCoroutine(GoInToEnum());
	}

	private IEnumerator GoInToEnum()
	{
		yield return new WaitForSeconds(0.01f);
		if (boss != null)
		{
			Vector3 portalTo = Vector3.zero;
			if (portalNum == 0 && portals[1] != null)
			{
				portalTo = portals[1].portalCenter;
				portals[1].isPortaling = true;
				portals[1].PlayPortalPS();
			}
			else if (portals[0] != null)
			{
				portalTo = portals[0].portalCenter;
				portals[0].isPortaling = true;
				portals[0].PlayPortalPS();
			}
			portalTo.z = boss.transform.position.z;
			boss.MoveBossTo(portalTo);
		}
		yield return new WaitForSeconds(0.01f);
		isPortaling = false;
		ComeOutOfPortal();
	}

	public void ComeOutOfPortal()
	{
		if (boss != null)
		{
			Vector3 bossVelocityTo = hitVel;
			float num = 0f;
			float num2 = 0f;
			if (portalNum == 0 && portals[1] != null)
			{
				num = portals[0].transform.rotation.eulerAngles.z;
				num2 = portals[1].transform.rotation.eulerAngles.z;
			}
			else if (portals[0] != null)
			{
				num = portals[1].transform.rotation.eulerAngles.z;
				num2 = portals[0].transform.rotation.eulerAngles.z;
			}
			if (Mathf.Abs(num) < 5f)
			{
				if (Mathf.Abs(num2) < 5f)
				{
					bossVelocityTo.y = 0f - bossVelocityTo.y;
				}
				else if (Mathf.Abs(num2 - 90f) < 5f)
				{
					bossVelocityTo.x = bossVelocityTo.y;
					bossVelocityTo.y = 0f;
				}
				else if (!(Mathf.Abs(num2 - 180f) < 5f) && Mathf.Abs(num2 - 270f) < 5f)
				{
					bossVelocityTo.x = 0f - bossVelocityTo.y;
					bossVelocityTo.y = 0f;
				}
			}
			else if (Mathf.Abs(num - 90f) < 5f)
			{
				if (Mathf.Abs(num2) < 5f)
				{
					bossVelocityTo.y = bossVelocityTo.x;
					bossVelocityTo.x = 0f;
				}
				else if (Mathf.Abs(num2 - 90f) < 5f)
				{
					bossVelocityTo.x = 0f - bossVelocityTo.x;
				}
				else if (Mathf.Abs(num2 - 180f) < 5f)
				{
					bossVelocityTo.y = 0f - bossVelocityTo.x;
					bossVelocityTo.x = 0f;
				}
				else if (!(Mathf.Abs(num2 - 270f) < 5f))
				{
				}
			}
			else if (Mathf.Abs(num - 180f) < 5f)
			{
				if (!(Mathf.Abs(num2) < 5f))
				{
					if (Mathf.Abs(num2 - 90f) < 5f)
					{
						bossVelocityTo.x = 0f - bossVelocityTo.y;
						bossVelocityTo.y = 0f;
					}
					else if (Mathf.Abs(num2 - 180f) < 5f)
					{
						bossVelocityTo.y = 0f - bossVelocityTo.y;
					}
					else if (Mathf.Abs(num2 - 270f) < 5f)
					{
						bossVelocityTo.x = bossVelocityTo.y;
						bossVelocityTo.y = 0f;
					}
				}
			}
			else if (Mathf.Abs(num - 270f) < 5f)
			{
				if (Mathf.Abs(num2) < 5f)
				{
					bossVelocityTo.y = 0f - bossVelocityTo.x;
					bossVelocityTo.x = 0f;
				}
				else if (!(Mathf.Abs(num2 - 90f) < 5f))
				{
					if (Mathf.Abs(num2 - 180f) < 5f)
					{
						bossVelocityTo.y = bossVelocityTo.x;
						bossVelocityTo.x = 0f;
					}
					else if (Mathf.Abs(num2 - 270f) < 5f)
					{
						bossVelocityTo.x = 0f - bossVelocityTo.x;
					}
				}
			}
			boss.SetBossVelocityTo(bossVelocityTo);
		}
		StartCoroutine(ComeOutOfEnum());
	}

	private IEnumerator ComeOutOfEnum()
	{
		yield return new WaitForSeconds(0.5f);
		if (portalNum == 0 && portals[1] != null)
		{
			portals[1].isPortaling = false;
		}
		else if (portals[0] != null)
		{
			portals[0].isPortaling = false;
		}
	}

	public void BeforeDestroy()
	{
		isPortaling = true;
		StartCoroutine(DestroyEnum());
	}

	private IEnumerator DestroyEnum()
	{
		StopCoroutine("SizeToOne");
		yield return StartCoroutine(SizeToZero());
		DestroyWeapon();
	}

	public PortalWeaponScript GetOtherPortal()
	{
		if (portalNum == 0 && portals[1] != null)
		{
			return portals[1];
		}
		if (portals[0] != null)
		{
			return portals[0];
		}
		return null;
	}

	public void LineUpWithWall(Vector3 size, Vector3 pos)
	{
		Vector3 eulerAngles = base.transform.rotation.eulerAngles;
		if (size.x < size.y)
		{
			onWall = true;
			if (pos.x > 0f)
			{
				eulerAngles.z = -90f;
			}
			else
			{
				eulerAngles.z = 90f;
			}
		}
		else
		{
			onWall = false;
			if (pos.y > 0f)
			{
				eulerAngles.z = 0f;
			}
			else
			{
				eulerAngles.z = 180f;
			}
		}
		GHTool.RotateTo(base.gameObject, eulerAngles, 0f);
		base.rigidbody.isKinematic = true;
		portalCenter = spawnPoint.position;
		portalCounter++;
		if (portalCounter > 1)
		{
			portalCounter = 0;
		}
		if (portals[portalCounter] != null)
		{
			portals[portalCounter].DestroyWeapon();
		}
		portals[portalCounter] = this;
		if (onWall)
		{
			psVer.SetActive(value: true);
		}
		else
		{
			psHor.SetActive(value: true);
		}
	}

	public void PlayPortalPS()
	{
		GameObject gameObject = null;
		gameObject = (onWall ? portalPSV : portalPSH);
		if (gameObject != null)
		{
			PlayScene.instance.InstantiateManagedGO(gameObject, base.transform.position, Quaternion.identity);
		}
	}

	private IEnumerator SizeToOne()
	{
		float stepSize = 0.01f;
		while ((double)base.transform.localScale.x < 1.0)
		{
			yield return new WaitForSeconds(0.01f);
			Vector3 scale = base.transform.localScale;
			stepSize += 0.001f;
			Vector3 addTo = Vector3.one * stepSize;
			scale += addTo;
			if (scale.x > 1f)
			{
				scale = Vector3.one;
			}
			base.transform.localScale = scale;
		}
	}

	private IEnumerator SizeToZero()
	{
		GHTool.PlaySound(portaling, base.transform.position);
		while ((double)base.transform.localScale.x > 0.1)
		{
			yield return new WaitForSeconds(0.01f);
			Vector3 scale = base.transform.localScale;
			Vector3 addTo = Vector3.one * 0.1f;
			scale -= addTo;
			base.transform.localScale = scale;
		}
	}
}
