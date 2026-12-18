using UnityEngine;

public class KissRemainsScript : MonoBehaviour
{
	public Color[] randomColours;

	private void Start()
	{
		tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
		if (component != null && randomColours != null && randomColours.Length > 0)
		{
			int max = randomColours.Length / (3 - GameController.instance.GetWeaponLevel(WeaponType.Kiss));
			component.color = randomColours[Random.Range(0, max)];
		}
	}
}
