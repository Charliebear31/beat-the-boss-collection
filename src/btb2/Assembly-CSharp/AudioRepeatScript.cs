using System.Collections;
using UnityEngine;

public class AudioRepeatScript : MonoBehaviour
{
	public bool playSoundOnStart;

	public float volume = 1f;

	public float repeateGap = 0.4f;

	public AudioClip repeatSound;

	public bool playAtTransform;

	private bool isPlaying;

	private IEnumerator PlaySound()
	{
		while (base.gameObject.active)
		{
			if (playAtTransform)
			{
				GHTool.PlaySound(repeatSound, base.transform.position, volume);
			}
			else
			{
				GHTool.PlaySound(repeatSound, volume);
			}
			yield return new WaitForSeconds(repeateGap);
		}
		yield return null;
	}

	public void StartLoop()
	{
		isPlaying = true;
		StopCoroutine("PlaySound");
		StartCoroutine("PlaySound");
	}

	public void StopLoop()
	{
		isPlaying = false;
		StopCoroutine("PlaySound");
	}

	private void Start()
	{
		if (playSoundOnStart)
		{
			StartLoop();
		}
	}

	private void Update()
	{
	}

	public bool IsPlaying()
	{
		return isPlaying;
	}
}
