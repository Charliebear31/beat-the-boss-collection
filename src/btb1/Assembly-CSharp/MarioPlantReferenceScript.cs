using System.Collections;
using UnityEngine;

public class MarioPlantReferenceScript : MonoBehaviour
{
	public GameObject FlowerHead;

	public GameObject PSemmiter;

	public float destroyTime;

	private void Start()
	{
		StartCoroutine("destoryObject");
	}

	private IEnumerator destoryObject()
	{
		yield return new WaitForSeconds(destroyTime);
		FlowerHead.GetComponent<MarioPlantBiteWeaponScript>().detatchBoss();
		GameObject emmiter = Object.Instantiate(PSemmiter, base.transform.position, Quaternion.identity) as GameObject;
		Object.Destroy(base.gameObject);
	}

	public void ResetDestroyTimer(float newDestroyTime)
	{
		destroyTime = newDestroyTime;
		StopCoroutine("destoryObject");
		StartCoroutine("destoryObject");
	}

	public void ResetDestroyTimer()
	{
		StopCoroutine("destoryObject");
		StartCoroutine("destoryObject");
	}
}
