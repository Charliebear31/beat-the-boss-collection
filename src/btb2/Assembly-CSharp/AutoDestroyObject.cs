using System.Collections;
using UnityEngine;

public class AutoDestroyObject : MonoBehaviour
{
	public delegate void DestroyObjectCall();

	public float destroyTime;

	public bool fadeOut;

	public float fadeOutTime;

	public bool fadeOutOnly = true;

	public bool jumpOffScreen;

	public float jumpDirectionForce;

	public float jumpUpwardForce;

	public bool jumpDirectionRight;

	public bool jumpDirectionLeft;

	public bool useParticleSystem;

	public GameObject autoDestroyPS;

	public float effectsTime = 1f;

	public DestroyObjectCall destroyObjectCall;

	private void Start()
	{
		StartCoroutine("destoryObject");
	}

	private IEnumerator destoryObject()
	{
		yield return new WaitForSeconds(destroyTime);
		StartCoroutine(doDestroyObject());
	}

	public IEnumerator doDestroyObject()
	{
		if (useParticleSystem)
		{
			GameObject destroyPS = Object.Instantiate(autoDestroyPS) as GameObject;
			destroyPS.gameObject.transform.position = base.gameObject.transform.position;
		}
		if (fadeOut)
		{
			GHTool.FadeTo(base.gameObject, 0f, fadeOutTime);
			if (fadeOutOnly)
			{
				yield return new WaitForSeconds(fadeOutTime + 0.001f);
			}
		}
		if (jumpOffScreen && !fadeOutOnly)
		{
			base.gameObject.GetComponent<Collider>().isTrigger = true;
			Rigidbody rigidBody = base.gameObject.GetComponent<Rigidbody>();
			base.gameObject.transform.parent = null;
			rigidBody.isKinematic = false;
			rigidBody.useGravity = true;
			if (jumpDirectionRight && !jumpDirectionLeft)
			{
				base.gameObject.GetComponent<Rigidbody>().AddForce(jumpDirectionForce, 0f, 0f);
				base.gameObject.GetComponent<Rigidbody>().AddForce(0f, jumpUpwardForce, 0f);
			}
			if (jumpDirectionLeft && !jumpDirectionRight)
			{
				base.gameObject.GetComponent<Rigidbody>().AddForce(0f - jumpDirectionForce, 0f, 0f);
				base.gameObject.GetComponent<Rigidbody>().AddForce(0f, jumpUpwardForce, 0f);
			}
			if (jumpDirectionRight && jumpDirectionLeft)
			{
				if ((int)(Random.value * 10f) > 5)
				{
					base.gameObject.GetComponent<Rigidbody>().AddForce(jumpDirectionForce, 0f, 0f);
					base.gameObject.GetComponent<Rigidbody>().AddForce(0f, jumpUpwardForce, 0f);
				}
				else
				{
					base.gameObject.GetComponent<Rigidbody>().AddForce(0f - jumpDirectionForce, 0f, 0f);
					base.gameObject.GetComponent<Rigidbody>().AddForce(0f, jumpUpwardForce, 0f);
				}
			}
		}
		if ((fadeOut || jumpOffScreen) && !fadeOutOnly)
		{
			yield return new WaitForSeconds(effectsTime + 0.001f);
		}
		WeaponScript weaponScript = base.gameObject.GetComponent<WeaponScript>();
		if (weaponScript != null)
		{
			weaponScript.DestroyWeapon();
			yield break;
		}
		if (destroyObjectCall != null)
		{
			destroyObjectCall();
		}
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
