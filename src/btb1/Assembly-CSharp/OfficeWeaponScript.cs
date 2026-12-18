using UnityEngine;

public class OfficeWeaponScript : MonoBehaviour
{
	public WeaponType weaponType = WeaponType.None;

	protected bool isSelected;

	protected Vector3 initialPosition;

	protected virtual void Start()
	{
		initialPosition = base.transform.localPosition;
	}

	private void Update()
	{
	}

	public virtual void OfficeWeaponAction()
	{
		if (!isSelected)
		{
			base.gameObject.transform.localPosition = GHConst.OFF_SCREEN_VECTOR3;
			isSelected = true;
		}
	}

	public virtual void OfficeWeaponDeselectAction()
	{
		if (isSelected)
		{
			base.transform.localPosition = initialPosition;
			isSelected = false;
		}
	}
}
