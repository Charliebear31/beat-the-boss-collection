using UnityEngine;

public class PaintballSplatScript : MonoBehaviour
{
	public float minScale = 0.2f;

	public float maxScale = 0.8f;

	public string imageName = "PaintballSplash";

	public int imageCount = 4;

	private void Start()
	{
		base.gameObject.GetComponent<tk2dSprite>().spriteId = base.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName(imageName + Random.Range(0, imageCount));
		float num = Random.Range(minScale, maxScale);
		base.transform.localScale = new Vector3(num, num, num);
		float angle = Random.value * 360f;
		base.transform.Rotate(Vector3.forward, angle);
	}
}
