using System.Collections;
using UnityEngine;

public class LauncherScript : MonoBehaviour
{
	public float bulletShellPopForce = 200f;

	public GameObject bulletShellPrefab;

	public int[] AMMO = new int[3] { -1, -1, -1 };

	public float[] AMMO_RELOAD_TIME = new float[3];

	public AudioClip reloadSound;

	protected int ammoRemain = -1;

	protected float ammoReloadTimer;

	protected ParticleEmitter[] gunFirePE;

	public int CurrentLevel { get; set; }

	protected virtual void Start()
	{
		ammoRemain = AMMO[CurrentLevel];
		Transform transform = base.gameObject.transform.FindChild("GunFirePS1");
		if (transform != null)
		{
			gunFirePE = transform.gameObject.GetComponentsInChildren<ParticleEmitter>();
		}
	}

	protected virtual void Update()
	{
		if (ammoReloadTimer > 0f)
		{
			ammoReloadTimer -= Time.deltaTime;
		}
	}

	public virtual bool IsReloadingAmmo()
	{
		if (AMMO[CurrentLevel] == -1)
		{
			return false;
		}
		return ammoReloadTimer > 0f;
	}

	public virtual bool DecrementAmmoAndReload()
	{
		if (ammoRemain <= 1)
		{
			ammoRemain = AMMO[CurrentLevel];
			ammoReloadTimer = AMMO_RELOAD_TIME[CurrentLevel];
			StartCoroutine(WaitAndPlayReloadSound());
			return true;
		}
		ammoRemain--;
		return false;
	}

	private IEnumerator WaitAndPlayReloadSound()
	{
		yield return new WaitForSeconds(0.2f);
		GHUtility.PlaySound(reloadSound, base.gameObject.transform.position);
	}

	public void RotateLauncher(Vector3 aimPosition)
	{
		if (aimPosition != Vector3.zero)
		{
			Quaternion rotation = Quaternion.LookRotation(aimPosition, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			base.gameObject.transform.rotation = rotation;
		}
	}

	public GameObject PopBulletShell(Vector3 launcherPosition)
	{
		if (bulletShellPrefab == null)
		{
			return null;
		}
		Vector3 vector = new Vector3(Random.Range(-0.4f, 0.4f), 1f, 0f);
		Vector3 position = launcherPosition;
		position.z = -0.48f;
		GameObject gameObject = Object.Instantiate(bulletShellPrefab, position, Quaternion.identity) as GameObject;
		gameObject.transform.Rotate(0f, 0f, 100f);
		gameObject.rigidbody.AddForce(vector.normalized * bulletShellPopForce * gameObject.rigidbody.mass);
		return gameObject;
	}

	public virtual void FireLauncherAction()
	{
		if (gunFirePE == null)
		{
			return;
		}
		ParticleEmitter[] array = gunFirePE;
		foreach (ParticleEmitter particleEmitter in array)
		{
			if (particleEmitter != null)
			{
				particleEmitter.Emit();
			}
		}
	}
}
