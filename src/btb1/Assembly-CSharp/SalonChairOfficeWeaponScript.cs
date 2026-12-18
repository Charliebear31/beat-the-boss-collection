using UnityEngine;

public class SalonChairOfficeWeaponScript : OfficeWeaponScript
{
	public Color chairColour = Color.white;

	private GameObject theSalonChair;

	protected override void Start()
	{
		base.Start();
		GetComponent<tk2dSprite>().color = chairColour;
	}

	public override void OfficeWeaponAction()
	{
		GameObject original = Resources.Load(string.Concat("Prefabs/Weapon Prefabs/", weaponType, "Prefab")) as GameObject;
		theSalonChair = Object.Instantiate(original, base.transform.position, base.transform.rotation) as GameObject;
		theSalonChair.GetComponent<tk2dSprite>().color = chairColour;
		base.OfficeWeaponAction();
	}

	public override void OfficeWeaponDeselectAction()
	{
		base.OfficeWeaponDeselectAction();
		if (theSalonChair != null)
		{
			theSalonChair.GetComponent<SalonChairWeaponScript>().playSwingSound();
			base.transform.position = theSalonChair.transform.position;
			GHUtility.MoveTo(base.gameObject, initialPosition, 0.4f);
			theSalonChair.GetComponent<SalonChairWeaponScript>().detachBoss();
			Object.Destroy(theSalonChair);
		}
	}
}
