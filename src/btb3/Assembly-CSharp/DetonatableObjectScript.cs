using System.Collections;
using UnityEngine;

public class DetonatableObjectScript : MonoBehaviour
{
	public delegate void DetonateCall();

	public bool canDetonate = true;

	private bool detonated;

	public float detonateDelay = 0.4f;

	public DetonateCall detonateCall;

	public bool DoDestroyOnDetonate = true;

	protected virtual IEnumerator DetonateWithDelayIEnum()
	{
		yield return new WaitForSeconds(detonateDelay);
		if (canDetonate && !detonated && DoDestroyOnDetonate)
		{
			detonated = true;
			WeaponScript component = base.gameObject.GetComponent<WeaponScript>();
			if (component != null && DoDestroyOnDetonate)
			{
				if (detonateCall != null)
				{
					detonateCall();
				}
				component.DoExplosion(base.transform.position);
				component.DestroyWeapon();
			}
			else if (DoDestroyOnDetonate)
			{
				if (detonateCall != null)
				{
					detonateCall();
				}
				Object.Destroy(base.gameObject);
			}
		}
		else if (!DoDestroyOnDetonate && detonateCall != null)
		{
			detonateCall();
		}
	}

	public virtual void DetonateNow()
	{
		StartCoroutine(DetonateWithDelayIEnum());
	}
}
