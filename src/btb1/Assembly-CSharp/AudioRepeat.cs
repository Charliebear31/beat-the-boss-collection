using System.Collections;
using UnityEngine;

public class AudioRepeat : MonoBehaviour
{
	public float volume = 1f;

	public float repeateGap = 0.4f;

	public AudioClip repeatSound;

	public bool playAtTransform;

	public bool isEnabled = true;

	private IEnumerator PlaySound()
	{
		while (base.gameObject.active)
		{
			if (isEnabled)
			{
				if (playAtTransform)
				{
					GHUtility.PlaySound(repeatSound, base.transform.position, volume);
				}
				else
				{
					GHUtility.PlaySound(repeatSound, volume);
				}
			}
			yield return new WaitForSeconds(repeateGap);
		}
		yield return null;
	}

	private void Start()
	{
		StartCoroutine(PlaySound());
	}

	private void Update()
	{
	}
}
