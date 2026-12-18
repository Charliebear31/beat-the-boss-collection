using System;
using System.Collections;
using UnityEngine;

public class EarthquakeWeaponManager : WeaponManager
{
	public float ScreenShakeIntensity = 0.1f;

	public float ScreenShakeDecayRate = 0.01f;

	public GameObject WallExplosionPS;

	public GameObject BoulderPrefab;

	public float[] BoulderChance = new float[2] { 0.2f, 0.4f };

	public AudioClip EarthquakeSound;

	private AudioSource quakeSound;

	private Bounds cameraBounds;

	private bool isQuaking;

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			cameraBounds = new Bounds(PlayScene.instance.mainCamera.transform.position, new Vector3(3f, 2f, 0f));
			InvokeRepeating("EarthQuake", coolDownInitialAutoFire, coolDownAutoFire[GetWeaponLevel()]);
			PlayScene.instance.mainCameraScript.shakeCamera(ScreenShakeIntensity, 0f);
			isQuaking = true;
			StopCoroutine("FadeEarthquakeSound");
			if (quakeSound != null)
			{
				quakeSound.Stop();
			}
			quakeSound = SoundManager.instance.PlaySound(EarthquakeSound);
			if (quakeSound != null)
			{
				quakeSound.loop = true;
			}
			break;
		case TouchType.OnEnded:
			if (isQuaking)
			{
				CancelInvoke("EarthQuake");
				StartCoroutine("FadeEarthquakeSound");
				PlayScene.instance.mainCameraScript.shakeCamera(ScreenShakeIntensity, ScreenShakeIntensity * ScreenShakeDecayRate);
				isQuaking = false;
			}
			break;
		}
	}

	private void EarthQuake()
	{
		Vector3 iWeaponPosition = new Vector3(UnityEngine.Random.Range(cameraBounds.min.x, cameraBounds.max.x), UnityEngine.Random.Range(cameraBounds.min.y, cameraBounds.max.y), -0.54f);
		GameObject gameObject = UnityEngine.Object.Instantiate(weaponPrefab);
		WeaponScript weaponScript = null;
		if (gameObject != null)
		{
			weaponScript = gameObject.GetComponent<WeaponScript>();
			WeaponScript weaponScript2 = weaponScript;
			weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
			weaponScript.InitWeaponScript(iWeaponPosition, GetWeaponLevel());
		}
		if (WallExplosionPS != null)
		{
			Vector3 vector = Vector3.zero;
			Quaternion rotation = Quaternion.identity;
			if (UnityEngine.Random.value < 0.5f)
			{
				float value = UnityEngine.Random.value;
				vector = new Vector3(UnityEngine.Random.Range(cameraBounds.min.x, cameraBounds.max.x), (!(value < 0.5f)) ? cameraBounds.max.y : cameraBounds.min.y, -0.7f);
			}
			else
			{
				float value2 = UnityEngine.Random.value;
				vector = new Vector3((!(value2 < 0.5f)) ? cameraBounds.max.x : cameraBounds.min.x, UnityEngine.Random.Range(cameraBounds.min.y, cameraBounds.max.y), -0.7f);
				rotation = Quaternion.Euler(0f, 0f, 90f * ((!(value2 < 0.5f)) ? 1f : (-1f)));
			}
			UnityEngine.Object.Instantiate(WallExplosionPS, vector, rotation);
			Collider[] array = Physics.OverlapSphere(vector, weaponScript.explosionRadius);
			Collider[] array2 = array;
			foreach (Collider collider in array2)
			{
				if ((bool)collider && (bool)collider.GetComponent<Rigidbody>())
				{
					collider.GetComponent<Rigidbody>().AddExplosionForce(weaponScript.explosionForce, vector, weaponScript.explosionRadius, weaponScript.explosionUpwardMult);
				}
			}
		}
		if (UnityEngine.Random.value < BoulderChance[GetWeaponLevel()])
		{
			GameObject gameObject2 = UnityEngine.Object.Instantiate(BoulderPrefab);
			if (gameObject2 != null)
			{
				MeteorWeaponScript component = gameObject2.GetComponent<MeteorWeaponScript>();
				component.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(component.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				component.InitWeaponScript(new Vector3(UnityEngine.Random.Range(cameraBounds.min.x, cameraBounds.max.x), cameraBounds.max.y + 0.3f, 0f), GetWeaponLevel());
				component.SetScale(UnityEngine.Random.Range(0.75f, 1f));
			}
		}
	}

	private IEnumerator FadeEarthquakeSound()
	{
		for (int i = 0; i < 10; i++)
		{
			if ((bool)quakeSound)
			{
				quakeSound.volume *= 0.8f;
			}
			yield return new WaitForSeconds(0.1f);
		}
		if ((bool)quakeSound)
		{
			quakeSound.Stop();
		}
	}
}
