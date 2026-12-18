using System.Collections;
using UnityEngine;

public class FireworkDisplay : MonoBehaviour
{
	public GameObject[] fireWorks;

	public AudioClip[] explosionSounds;

	public float spreadX;

	public float spreadY;

	public float pauseBetween;

	private void Start()
	{
		StartCoroutine(PlayFireWorks());
	}

	private IEnumerator PlayFireWorks()
	{
		while (true)
		{
			int rndValue = Random.Range(0, fireWorks.Length);
			Vector3 position = base.transform.position;
			position.x += Random.Range(0f - spreadX, spreadX);
			position.y += Random.Range(0f - spreadY, spreadY);
			SoundManager.instance.PlaySound(explosionSounds);
			GameObject newFireWork = Object.Instantiate(fireWorks[rndValue], position, Quaternion.identity);
			float waitTime = pauseBetween + Random.Range(-0.5f, 0.5f);
			if (waitTime < 0.1f)
			{
				waitTime = 0.1f;
			}
			yield return new WaitForSeconds(waitTime);
		}
	}
}
