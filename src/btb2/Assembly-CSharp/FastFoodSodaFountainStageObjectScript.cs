using System.Collections;
using UnityEngine;

public class FastFoodSodaFountainStageObjectScript : StageObjectScript
{
	public AutoShakeScript shaker;

	protected bool makingIce;

	public Transform iceCreatePoint;

	public GameObject iceCubePrefab;

	public AudioClip createIceSound;

	public GameObject iceCubeCreatePS;

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		if (!makingIce)
		{
			makingIce = true;
			StartCoroutine(CreateIce());
		}
	}

	protected IEnumerator CreateIce()
	{
		if (shaker != null)
		{
			shaker.shakeFlag = true;
		}
		if (createIceSound != null)
		{
			GHTool.PlaySound(createIceSound, base.gameObject.transform.position, 2.5f);
		}
		yield return new WaitForSeconds(0.5f);
		if (iceCubePrefab != null && iceCreatePoint != null)
		{
			GameObject scube = WeaponManagerHandler.InstantiateWeapon(iceCubePrefab);
			Vector3 scubePos = iceCreatePoint.position;
			scubePos.z = -0.54f;
			scube.transform.position = scubePos;
			scube.GetComponent<Rigidbody>().AddForce(Vector3.right * (Random.value * 75f), ForceMode.Acceleration);
		}
		if (iceCubeCreatePS != null && iceCreatePoint != null)
		{
			PlayScene.instance.InstantiateManagedGO(iceCubeCreatePS, iceCreatePoint.position, Quaternion.identity);
		}
		if (shaker != null)
		{
			shaker.shakeFlag = false;
		}
		makingIce = false;
	}
}
