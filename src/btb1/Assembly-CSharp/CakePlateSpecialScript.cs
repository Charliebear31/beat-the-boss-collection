using UnityEngine;

public class CakePlateSpecialScript : MonoBehaviour
{
	public GameObject onDestroyPrefab;

	public void Start()
	{
	}

	private void OnDestroy()
	{
		if (onDestroyPrefab != null)
		{
			GameObject iWeaponGameObject = Object.Instantiate(onDestroyPrefab, base.transform.position, base.transform.rotation) as GameObject;
			new MessageAddWeaponToArray(WeaponArray.Projectile, iWeaponGameObject);
		}
	}
}
