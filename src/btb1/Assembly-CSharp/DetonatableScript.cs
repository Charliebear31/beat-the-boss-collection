using System.Collections;
using UnityEngine;

public class DetonatableScript : MonoBehaviour
{
	public bool canDetonate = true;

	private bool detonated;

	public float detonateDelay = 0.4f;

	private IEnumerator DetonateWithDelayIEnum()
	{
		yield return new WaitForSeconds(detonateDelay);
		if (canDetonate && !detonated)
		{
			WeaponScript weaponScript = base.gameObject.GetComponent<WeaponScript>();
			if (weaponScript != null)
			{
				detonated = true;
				weaponScript.DoExplosion(weaponScript.explosionRadius, weaponScript.explosionForce, weaponScript.explosionUpwardMult, base.transform.position);
				weaponScript.DestroyWeapon();
			}
		}
	}

	public void DetonateNow()
	{
		StartCoroutine(DetonateWithDelayIEnum());
	}

	private void Start()
	{
	}

	private void Update()
	{
	}
}
