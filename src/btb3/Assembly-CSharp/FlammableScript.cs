using System;
using UnityEngine;

public class FlammableScript : MonoBehaviour
{
	public delegate void OnFireDelegate();

	public float objectRadius = 0.5f;

	public float spreadFireDistance = 0.2f;

	public float spreadFireCooldown = 2f;

	public int fireAmount = 10;

	public float burnTimeUntilDestroy = 10f;

	public bool DoExplosionInsteadOfDestroy;

	public GameObject FirePrefab;

	public OnFireDelegate onFireDelegate;

	public AudioClip FireBurningSound;

	private AudioSource source;

	private const int AUDIOSOURCE_MAX = 20;

	private static int AudiosourceNum;

	private bool PlayingSound;

	private const float MAX_VOLUME_AT_RADIUS = 0.5f;

	public bool isOnFire { get; private set; }

	private void Awake()
	{
		isOnFire = false;
	}

	public void SetOnFire()
	{
		if (isOnFire)
		{
			return;
		}
		isOnFire = true;
		InvokeRepeating("SpreadFire", spreadFireCooldown, spreadFireCooldown);
		Invoke("DestroyObject", burnTimeUntilDestroy);
		for (int i = 0; i < fireAmount; i++)
		{
			Vector3 localPosition = UnityEngine.Random.insideUnitCircle * objectRadius;
			GameObject gameObject = UnityEngine.Object.Instantiate(FirePrefab);
			gameObject.transform.parent = base.gameObject.transform;
			gameObject.transform.localPosition = localPosition;
			MolotovFireScript component = gameObject.GetComponent<MolotovFireScript>();
			component.Init(burnTimeUntilDestroy, burnTimeUntilDestroy, base.gameObject.GetComponent<WeaponScript>().weaponID);
		}
		if (onFireDelegate != null)
		{
			onFireDelegate();
		}
		if (AudiosourceNum < 20 && !SoundManager.instance.IsSoundMuted())
		{
			source = base.gameObject.AddComponent<AudioSource>();
			source.clip = FireBurningSound;
			source.loop = true;
			source.volume = Mathf.Min(1f, objectRadius / 0.5f);
			source.Play();
			PlayingSound = true;
			AudiosourceNum++;
			if (GameModel.isTestMode)
			{
				Debug.Log("Audio Souce #: " + AudiosourceNum);
			}
			WeaponScript component2 = base.gameObject.GetComponent<WeaponScript>();
			component2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(component2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
		}
	}

	public void SpreadFire()
	{
		StartFire(base.gameObject.transform.position, objectRadius + spreadFireDistance);
	}

	public static void StartFire(Vector3 pos, float radius)
	{
		Collider[] array = Physics.OverlapSphere(pos, radius);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			FlammableScript component = collider.gameObject.GetComponent<FlammableScript>();
			if (!(component == null) && !component.isOnFire)
			{
				component.SetOnFire();
			}
		}
	}

	public void PutOutFire()
	{
		if (!isOnFire)
		{
			return;
		}
		isOnFire = false;
		CancelInvoke("SpreadFire");
		CancelInvoke("DestroyObject");
		Collider[] array = Physics.OverlapSphere(base.gameObject.transform.position, objectRadius);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if (collider.gameObject.GetComponent<MolotovFireScript>() != null)
			{
				UnityEngine.Object.Destroy(collider.gameObject);
			}
		}
		if (PlayingSound)
		{
			PlayingSound = false;
			source.Stop();
			UnityEngine.Object.Destroy(source);
			AudiosourceNum--;
			if (GameModel.isTestMode)
			{
				Debug.Log("Audio Souce #: " + AudiosourceNum);
			}
		}
	}

	private void DestroyWeaponHandler(WeaponScript script)
	{
		if (PlayingSound)
		{
			PlayingSound = false;
			AudiosourceNum--;
			if (GameModel.isTestMode)
			{
				Debug.Log("Audio Souce #: " + AudiosourceNum);
			}
			if (AudiosourceNum < 0)
			{
				AudiosourceNum = 0;
			}
		}
	}

	private void DestroyObject()
	{
		WeaponScript component = base.gameObject.GetComponent<WeaponScript>();
		if (DoExplosionInsteadOfDestroy)
		{
			if (component != null)
			{
				component.DoExplosion(base.gameObject.transform.position);
			}
			else
			{
				UnityEngine.Object.Destroy(base.gameObject);
			}
		}
		else if (component != null)
		{
			component.DestroyWeapon();
		}
		else
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}
}
