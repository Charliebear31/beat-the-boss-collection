using UnityEngine;

public class PumpkinChunkWeaponScript : GrenadeWeaponScript
{
	public float minExplosionTime = 1f;

	public float maxExplosionTime = 5f;

	public string[] pumpkinChunkImage;

	public float imageSwitchTime = 0.2f;

	private int currentImageIndex;

	private new void Start()
	{
		explosionTime = Random.Range(minExplosionTime, maxExplosionTime);
		base.Start();
		if (pumpkinChunkImage.Length > 1)
		{
			InvokeRepeating("switchImage", imageSwitchTime, imageSwitchTime);
		}
	}

	private void switchImage()
	{
		currentImageIndex++;
		if (currentImageIndex == pumpkinChunkImage.Length)
		{
			currentImageIndex = 0;
		}
		GHTool.SwitchImageTo(base.gameObject, pumpkinChunkImage[currentImageIndex]);
	}
}
