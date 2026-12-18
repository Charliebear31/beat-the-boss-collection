using System.Collections;
using UnityEngine;

public class MissileWingScript : MonoBehaviour
{
	public float cycleTime = 1f;

	public string[] imageName;

	private void Start()
	{
		StartCoroutine(Animate());
	}

	public IEnumerator Animate()
	{
		tk2dSprite image = GetComponent<tk2dSprite>();
		while (image != null)
		{
			for (int i = 0; i < imageName.Length; i++)
			{
				image.SetSprite(imageName[i]);
				yield return new WaitForSeconds(cycleTime / (float)imageName.Length);
			}
		}
	}
}
