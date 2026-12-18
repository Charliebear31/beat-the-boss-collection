using System.Collections;
using UnityEngine;

public class CoffeeCustomizationIconScript : MonoBehaviour
{
	public float rotateTime = 0.5f;

	public float rotateAngle = 135f;

	public Transform cupTip;

	public GameObject spillingPrefab;

	public GameObject steamPrefab;

	protected GameObject coffeeSteamPrefab;

	protected GameObject coffeeLiquidPrefab;

	protected Vector3 cupPosition = Vector3.zero;

	protected ParticleSystem coffeeLiquidPrefabPS;

	protected virtual void Start()
	{
		if (cupTip != null)
		{
			cupPosition = cupTip.transform.position;
		}
		else
		{
			cupPosition = base.gameObject.transform.position;
		}
		if (steamPrefab != null)
		{
			coffeeSteamPrefab = PlayScene.instance.InstantiateManagedGO(steamPrefab, cupPosition, Quaternion.identity);
		}
		if (spillingPrefab != null)
		{
			coffeeLiquidPrefab = PlayScene.instance.InstantiateManagedGO(spillingPrefab, cupPosition, Quaternion.identity);
		}
		if (coffeeLiquidPrefab != null)
		{
			coffeeLiquidPrefabPS = (ParticleSystem)coffeeLiquidPrefab.GetComponent("ParticleSystem");
		}
		if (coffeeLiquidPrefabPS != null)
		{
			coffeeLiquidPrefabPS.enableEmission = false;
		}
		StartCoroutine(RotateCupDown());
	}

	protected virtual void Update()
	{
		if (cupTip != null)
		{
			cupPosition = cupTip.transform.position;
		}
		else
		{
			cupPosition = base.gameObject.transform.position;
		}
		SpillCoffee();
		if (coffeeSteamPrefab != null)
		{
			coffeeSteamPrefab.transform.position = cupPosition;
		}
		if (coffeeLiquidPrefab != null)
		{
			coffeeLiquidPrefab.transform.position = cupPosition;
		}
	}

	protected void SpillCoffee()
	{
		float z = base.gameObject.transform.rotation.eulerAngles.z;
		if (z >= Mathf.Abs(rotateAngle) - 10f)
		{
			if (coffeeLiquidPrefabPS != null)
			{
				coffeeLiquidPrefabPS.enableEmission = true;
			}
		}
		else if (coffeeLiquidPrefabPS != null)
		{
			coffeeLiquidPrefabPS.enableEmission = false;
		}
	}

	protected virtual IEnumerator RotateCupDown()
	{
		GHTool.RotateBy(base.gameObject, new Vector3(0f, 0f, 0f - rotateAngle), rotateTime);
		yield return new WaitForSeconds(rotateTime * 2f);
		StartCoroutine(RotateCupUp());
	}

	protected virtual IEnumerator RotateCupUp()
	{
		GHTool.RotateBy(base.gameObject, new Vector3(0f, 0f, rotateAngle), rotateTime);
		yield return new WaitForSeconds(rotateTime * 2f);
		StartCoroutine(RotateCupDown());
	}

	protected virtual void OnDestroy()
	{
		if (coffeeSteamPrefab != null)
		{
			Object.Destroy(coffeeSteamPrefab);
		}
		if (coffeeLiquidPrefab != null)
		{
			Object.Destroy(coffeeLiquidPrefab);
		}
	}
}
