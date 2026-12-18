using System.Collections;
using UnityEngine;

public class AutoDestroyObject : MonoBehaviour
{
	public delegate void DestroyObjectCall();

	public float destroyTime;

	public bool useParticleSystem;

	public GameObject autoDestroyPS;

	public ParticleSystem rampDownPS;

	public ParticleSystem rampDownPS2;

	public DestroyObjectCall destroyObjectCall;

	public bool fadeOut;

	public float fadeOutTime;

	private void Start()
	{
		StartCoroutine("destoryObject");
	}

	private IEnumerator destoryObject()
	{
		yield return new WaitForSeconds(destroyTime);
		if (useParticleSystem && autoDestroyPS != null)
		{
			GameObject gameObject = Object.Instantiate(autoDestroyPS);
			gameObject.gameObject.transform.position = base.gameObject.transform.position;
		}
		if (destroyObjectCall != null)
		{
			destroyObjectCall();
		}
		if (rampDownPS != null && rampDownPS2 != null)
		{
			StartCoroutine(destroyAfterPS2(rampDownPS, rampDownPS2));
		}
		else if (rampDownPS != null)
		{
			StartCoroutine(destroyAfterPS(rampDownPS));
		}
		else if (fadeOut)
		{
			GHTool.FadeTo(base.gameObject, 0f, fadeOutTime);
			yield return new WaitForSeconds(fadeOutTime);
			Object.Destroy(base.gameObject);
		}
		else
		{
			Object.Destroy(base.gameObject);
		}
	}

	private IEnumerator destroyAfterPS(ParticleSystem ps)
	{
		ps.enableEmission = false;
		while (ps.IsAlive())
		{
			yield return new WaitForSeconds(0.1f);
		}
		Object.Destroy(base.gameObject);
	}

	private IEnumerator destroyAfterPS2(ParticleSystem ps, ParticleSystem ps2)
	{
		ps.enableEmission = false;
		ps2.enableEmission = false;
		while (ps.IsAlive() && ps2.IsAlive())
		{
			yield return new WaitForSeconds(0.1f);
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
