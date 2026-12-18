using UnityEngine;

public class CoinWeaponScript : WeaponScript
{
	protected bool isCoinOnTruck;

	public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.tag == "PlaygroundIceCreamTruck")
		{
			MonoBehaviour.print("touching coin: ");
		}
	}
}
