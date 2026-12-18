using System.Collections;
using UnityEngine;

public class AutoDestroyEmitterOld : MonoBehaviour
{
	public float stopEmitTime = 1f;

	public float destroyTimeAfterStopEmit = 3f;

	private void Start()
	{
		StartCoroutine("destoryObject");
	}

	private IEnumerator destoryObject()
	{
		yield return new WaitForSeconds(stopEmitTime);
		base.particleEmitter.emit = false;
		yield return new WaitForSeconds(destroyTimeAfterStopEmit);
		Object.Destroy(base.gameObject);
	}

	public void ResetStopEmitTimer(float newEmitTime)
	{
		stopEmitTime = newEmitTime;
		StopCoroutine("destoryObject");
		StartCoroutine("destoryObject");
	}

	public void ResetStopEmitTimer()
	{
		StopCoroutine("destoryObject");
		StartCoroutine("destoryObject");
	}
}
