using UnityEngine;

public class AudioRepeatScript : MonoBehaviour
{
	public AudioClip repeatSound;

	public bool playSoundOnStart;

	public float repeateGap = 0.4f;

	public bool getGapFromAudioClip;

	public float volume = 1f;

	public bool playAtTransform;

	private bool isPlaying;

	private float timer;

	private void Start()
	{
		if (getGapFromAudioClip)
		{
			repeateGap = repeatSound.length;
		}
		if (playSoundOnStart)
		{
			StartLoop();
		}
	}

	private void Update()
	{
		if (!isPlaying)
		{
			return;
		}
		timer -= Time.deltaTime;
		if (timer <= 0f)
		{
			if (playAtTransform)
			{
				SoundManager.instance.PlaySound(repeatSound, base.transform.position, volume);
			}
			else
			{
				SoundManager.instance.PlaySound(repeatSound, null, volume);
			}
			timer = repeateGap;
		}
	}

	public void StartLoop()
	{
		isPlaying = true;
		timer = 0f;
	}

	public void StopLoop()
	{
		isPlaying = false;
	}

	public bool IsPlaying()
	{
		return isPlaying;
	}
}
