using System.Collections;
using UnityEngine;

public class ElectricGrenadeCustomizationIconScript : MonoBehaviour
{
	private void Start()
	{
		StartCoroutine(BlinkGrenade());
	}

	private IEnumerator BlinkGrenade()
	{
		tk2dSprite sprite = GetComponent<tk2dSprite>();
		while (true)
		{
			sprite.SetSprite("ElectricGrenadeOn");
			yield return new WaitForSeconds(0.3f);
			sprite.SetSprite("ElectricGrenadeOff");
			yield return new WaitForSeconds(0.3f);
		}
	}
}
