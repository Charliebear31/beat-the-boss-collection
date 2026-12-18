using UnityEngine;

public class SoundOnImpact : MonoBehaviour
{
	public SoundEnum[] soundToPlay = new SoundEnum[2]
	{
		SoundEnum.soundImpact21,
		SoundEnum.soundImpact14
	};

	public AudioClip soundToPlayInstead;

	public float velocityToInduceFullSound = 0.5f;

	public float velocityFactor = 1f;

	public bool speedEffectsVolume = true;

	protected void OnCollisionEnter(Collision iCollision)
	{
		float num = 1f;
		if (speedEffectsVolume && base.gameObject.GetComponent<Rigidbody>() != null)
		{
			float magnitude = base.gameObject.GetComponent<Rigidbody>().velocity.magnitude;
			num = ((!(magnitude > velocityToInduceFullSound)) ? (magnitude / velocityToInduceFullSound) : 1f);
		}
		if (soundToPlayInstead != null)
		{
			SoundManager.instance.PlaySound(soundToPlayInstead, base.transform.position, num * velocityFactor);
		}
		else
		{
			SoundManager.instance.PlaySound(soundToPlay, base.transform.position, num * velocityFactor);
		}
	}
}
