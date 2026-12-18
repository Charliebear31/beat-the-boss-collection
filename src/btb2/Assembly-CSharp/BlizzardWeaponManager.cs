using System.Collections;
using UnityEngine;

public class BlizzardWeaponManager : WeaponManager
{
	public ParticleSystem[] BlizzardPS;

	public float BlizzardIntensity = 300f;

	private bool blizzardOn;

	private bool blizzardFromLeft = true;

	public float ScreenShakeIntensity = 0.005f;

	public float ScreenShakeDecayRate = 0.01f;

	public GameObject[] FlyingObjectPrefabs;

	public int MaxAmountPerPrefab = 5;

	public float CreateFlyingObjectChance = 0.5f;

	private AudioSource BlizzardSound;

	protected override void Start()
	{
		base.Start();
		Vector3 position = PlayScene.instance.mainCamera.transform.position;
		position.z = -0.5f;
		theTransform.position = position;
		PlayScene.instance.whiteLightController.SetPositionBack();
		BlizzardSound = GetComponent<AudioSource>();
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (iTouchType == TouchType.OnBegan && !blizzardOn)
		{
			blizzardOn = true;
			InvokeRepeating("Blizzard", coolDownInitialAutoFire, coolDownAutoFire[GetWeaponLevel()]);
			PlayScene.instance.whiteLightController.SetAlpha(0.6f, 3f, Color.gray);
			BlizzardPS[(!blizzardFromLeft) ? 1u : 0u].emissionRate = BlizzardIntensity;
			PlayScene.instance.mainCameraScript.shakeCamera(ScreenShakeIntensity, 0f);
			StopCoroutine("FadeSound");
			BlizzardSound.Stop();
			BlizzardSound.volume = 1f;
			BlizzardSound.Play();
		}
		else if (iTouchType == TouchType.OnEnded && blizzardOn)
		{
			blizzardOn = false;
			CancelInvoke("Blizzard");
			PlayScene.instance.whiteLightController.SetAlpha(0f, 3f, Color.gray);
			BlizzardPS[(!blizzardFromLeft) ? 1u : 0u].emissionRate = 0f;
			PlayScene.instance.mainCameraScript.shakeCamera(ScreenShakeIntensity, ScreenShakeIntensity * ScreenShakeDecayRate);
			StartCoroutine("FadeSound");
			blizzardFromLeft = !blizzardFromLeft;
		}
	}

	private void Blizzard()
	{
		GameObject gameObject = Object.Instantiate(weaponPrefab) as GameObject;
		if (gameObject != null)
		{
			WeaponScript component = gameObject.GetComponent<WeaponScript>();
			Vector3 position = BlizzardPS[(!blizzardFromLeft) ? 1u : 0u].transform.position;
			position.x *= 1.1f;
			position.y = PlayScene.instance.mainCamera.transform.position.y - 0.5f;
			component.InitWeaponScript(position, GetWeaponLevel());
		}
		Vector3 position2 = BlizzardPS[(!blizzardFromLeft) ? 1u : 0u].transform.position;
		for (int i = 0; i <= GetWeaponLevel(); i++)
		{
			if (FlyingObjectPrefabs[i] == null)
			{
				continue;
			}
			for (int j = 0; j < MaxAmountPerPrefab; j++)
			{
				if (Random.value < CreateFlyingObjectChance)
				{
					GameObject gameObject2 = Object.Instantiate(FlyingObjectPrefabs[i]) as GameObject;
					WeaponScript component2 = gameObject2.GetComponent<WeaponScript>();
					Vector3 iWeaponPosition = new Vector3(Random.Range(position2.x * 0.3f, position2.x * 1.4f), Random.Range(0f, 3f), 0f);
					component2.InitWeaponScript(iWeaponPosition, 1);
					Vector3 vector = Quaternion.Euler(0f, 0f, Random.Range(-20f, 20f)) * new Vector3(-1f, -1f, 0f);
					if (blizzardFromLeft)
					{
						vector = Quaternion.Euler(0f, 0f, 90f) * vector;
					}
					component2.rigidbody.AddForce(vector.normalized * launchForce, ForceMode.Acceleration);
				}
			}
		}
	}

	private IEnumerator FadeSound()
	{
		for (int i = 0; i < 10; i++)
		{
			BlizzardSound.volume *= 0.8f;
			yield return new WaitForSeconds(0.1f);
		}
		BlizzardSound.Stop();
	}
}
