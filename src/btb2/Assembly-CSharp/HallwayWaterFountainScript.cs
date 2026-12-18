using System.Collections;
using UnityEngine;

public class HallwayWaterFountainScript : StageObjectScript
{
	public AudioClip soundWater;

	public GameObject waterPS;

	public GameObject waterGunShot;

	public Transform muzzle;

	public GameObject waterGun;

	public GameObject waterGunInstantiated;

	protected WaterGunWeaponManager shooter;

	protected override void Start()
	{
		base.Start();
		canClick = true;
		waterGun.transform.position = new Vector3(theTransform.position.x, theTransform.position.y, waterGun.transform.position.z);
		shooter = waterGun.GetComponent<WaterGunWeaponManager>();
		shooter.muzzleTransform = muzzle;
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		NeedToFire();
	}

	protected void NeedToFire()
	{
		GameObject gameObject = GameObject.Find("head");
		if (gameObject == null)
		{
			MonoBehaviour.print("NO HEAD");
		}
		shooter.PublicCreateWeapon(null, gameObject.transform.position, theTransform.position, shooter.launchForce, TouchType.OnMoved);
	}

	protected IEnumerator TurnWaterOff()
	{
		yield return new WaitForSeconds(6f);
		if (waterPS != null)
		{
			waterPS.transform.particleSystem.enableEmission = false;
		}
	}
}
