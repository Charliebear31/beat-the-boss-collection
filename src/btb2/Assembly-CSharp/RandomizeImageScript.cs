using UnityEngine;

public class RandomizeImageScript : MonoBehaviour
{
	public string[] allImage;

	public bool weighted;

	public float[] imageWeight;

	private void Start()
	{
		if (allImage.Length <= 0)
		{
			return;
		}
		string sprite = string.Empty;
		if (weighted)
		{
			if (allImage.Length != imageWeight.Length)
			{
				Debug.LogError("allImage.Length != imageWeight.Length. Please check prefab settings.");
				return;
			}
			float num = 0f;
			float[] array = imageWeight;
			foreach (float num2 in array)
			{
				num += num2;
			}
			float num3 = Random.Range(0f, num);
			for (int j = 0; j < allImage.Length; j++)
			{
				num3 -= imageWeight[j];
				if (num3 <= 0f)
				{
					sprite = allImage[j];
					break;
				}
			}
		}
		else
		{
			sprite = allImage[Random.Range(0, allImage.Length)];
		}
		tk2dSprite component = GetComponent<tk2dSprite>();
		if (component != null)
		{
			component.SetSprite(sprite);
		}
	}
}
