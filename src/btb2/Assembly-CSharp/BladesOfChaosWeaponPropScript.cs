using UnityEngine;

public class BladesOfChaosWeaponPropScript : MonoBehaviour
{
	public GameObject EmmiterPS;

	private void Start()
	{
	}

	private void Update()
	{
	}

	public void TurnOffPs()
	{
		EmmiterPS.GetComponent<ParticleRenderer>().enabled = false;
	}

	public void TurnOnPs()
	{
		EmmiterPS.GetComponent<ParticleRenderer>().enabled = true;
	}
}
