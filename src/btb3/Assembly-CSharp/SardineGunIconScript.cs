using System.Collections;
using UnityEngine;

public class SardineGunIconScript : MonoBehaviour
{
	public GameObject Muzzle;

	private void Start()
	{
		StartCoroutine(FlapTheSardine());
	}

	private void Update()
	{
	}

	private IEnumerator FlapTheSardine()
	{
		yield return new WaitForSeconds(0.1f);
		GHTool.SwitchImageTo(Muzzle, "Sardine_flap1");
		yield return new WaitForSeconds(0.1f);
		GHTool.SwitchImageTo(Muzzle, "Sardine_flap2");
		if (Random.value < 0.5f)
		{
			GHTool.SwitchImageTo(Muzzle, "Sardine_flap1");
		}
		else
		{
			GHTool.SwitchImageTo(Muzzle, "Sardine_flap2");
		}
		yield return new WaitForSeconds(0.1f);
		StartCoroutine(FlapTheSardine());
	}
}
