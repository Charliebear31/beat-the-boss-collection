using System.Collections;
using UnityEngine;

public class GunWeaponScript : ArrowWeaponScript
{
	public bool destroyAfterAttached;

	public Vector3 MuzzlePosition = new Vector3(0f, 0f, 0f);

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
	}

	public virtual void FireBullet()
	{
		Transform transform = base.gameObject.transform;
		transform.localRotation = Quaternion.identity;
		transform.localPosition = new Vector3(MuzzlePosition.y, 0f - MuzzlePosition.x, MuzzlePosition.z);
		base.gameObject.rigidbody.AddRelativeForce(0f, (0f - initialForce) * base.gameObject.rigidbody.mass, 0f);
		GHUtility.PlaySound(creationSounds, base.transform.position);
		StartCoroutine(WaitAndReleaseParent());
	}

	public void FireShotgunBullet(int iNumBullet, int iTotalBullets)
	{
		Transform transform = base.gameObject.transform;
		transform.localRotation = Quaternion.identity;
		transform.localPosition = new Vector3(MuzzlePosition.y, 0f - MuzzlePosition.x, MuzzlePosition.z);
		float num = 10f;
		base.gameObject.rigidbody.AddRelativeForce(initialForce * (float)(iNumBullet - iTotalBullets / 2) / (float)iTotalBullets * num, (0f - initialForce) * base.gameObject.rigidbody.mass, 0f);
		GHUtility.PlaySound(creationSounds, base.transform.position);
		StartCoroutine(WaitAndReleaseParent());
	}

	private IEnumerator WaitAndReleaseParent()
	{
		yield return new WaitForSeconds(0.02f);
		if (base.gameObject.transform.parent != null && base.gameObject.transform.parent.gameObject.GetComponent<LauncherScript>() != null)
		{
			base.gameObject.transform.parent = base.gameObject.transform.parent.parent;
		}
		base.gameObject.transform.localScale = new Vector3(1f, 1f, 1f);
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.tag == "Launcher")
		{
			return;
		}
		bool flag = false;
		if (firstWallGO != null)
		{
		}
		if (!hasAttached)
		{
			bool flag2 = false;
			Vector3 position = base.transform.position;
			if (iCollision.gameObject.tag == "BodyPart")
			{
				position = (base.transform.position + iCollision.transform.position) / 2f;
				hasStabbedBoss = true;
				SendBossDamage(iCollision);
				if (willAttachToBoss)
				{
					flag2 = true;
					base.transform.parent = iCollision.transform;
				}
				GHUtility.PlaySound(collideBossSounds, base.transform.position);
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position, onWall: false);
			}
			else if (iCollision.gameObject.tag == "Wall")
			{
				if (!firstWallGrabbed)
				{
					firstWallGO = iCollision.gameObject;
					firstWallGrabbed = true;
					flag = true;
				}
				if (firstWallGrabbed && firstWallGO == iCollision.gameObject)
				{
					flag = true;
				}
				if (!flag)
				{
					if (willAttachToWall)
					{
						flag2 = true;
						base.transform.parent = iCollision.transform;
						prefabExplosion = PrefabPSWall;
					}
					GHUtility.PlaySound(collideWallSounds, base.transform.position);
					DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position, onWall: true);
				}
			}
			else
			{
				if (willAttachToWall)
				{
					flag2 = true;
					base.transform.parent = iCollision.transform;
					prefabExplosion = PrefabPSWall;
				}
				GHUtility.PlaySound(collideWallSounds, base.transform.position);
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position, onWall: true);
				MonoBehaviour.print("explode at other object:" + iCollision.gameObject.name);
			}
			if (!flag && flag2)
			{
				Object.Destroy(base.rigidbody);
			}
		}
		if (!flag)
		{
			hasAttached = true;
			if (destroyColliderAfterStabbed)
			{
				StartCoroutine(MakeWeaponLight());
			}
			if (willDetonateOtherObjects)
			{
				DetonateObject(iCollision.gameObject);
			}
			if (DESTROY_AFTER_EXPLOSION)
			{
				DestroyWeapon();
			}
		}
	}

	public virtual void DoExplosion(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition, bool onWall)
	{
		GameObject gameObject = GetCurrentExplosionPrefab();
		if (onWall)
		{
			gameObject = ((!(PrefabPSWall != null)) ? null : PrefabPSWall);
		}
		prefabExplosion = gameObject;
		base.DoExplosion(iRadius, iPower, iUpwardMult, iPosition);
	}

	public virtual void FireBulletAction()
	{
	}
}
