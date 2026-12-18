using System.Collections;
using UnityEngine;

public class AutoDestroyObject : MonoBehaviour
{
	public float destroyTime;

	public bool fadeOut;

	public float fadeOutTime;

	private void Start()
	{
		StartCoroutine("destoryObject");
	}

	private IEnumerator destoryObject()
	{
		yield return new WaitForSeconds(destroyTime);
		if (fadeOut)
		{
			GameController.instance.ghTool.FadeTo(base.gameObject, 0f, fadeOutTime);
			yield return new WaitForSeconds(fadeOutTime + 0.001f);
		}
		WeaponScript weaponScript = base.gameObject.GetComponent<WeaponScript>();
		if (weaponScript != null)
		{
			weaponScript.DestroyWeapon();
		}
		else
		{
			Object.Destroy(base.gameObject);
		}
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
