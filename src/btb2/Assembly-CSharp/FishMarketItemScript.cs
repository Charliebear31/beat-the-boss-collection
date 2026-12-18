using System.Collections;
using UnityEngine;

public class FishMarketItemScript : MonoBehaviour
{
	public GameObject LinkedObject;

	public float itemCooldown = 20f;

	protected bool ready = true;

	public GameObject getObject()
	{
		return LinkedObject;
	}

	public bool checkReady()
	{
		return ready;
	}

	public void useWeapon()
	{
		ready = false;
		base.gameObject.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
		StartCoroutine(cooldown());
	}

	private IEnumerator cooldown()
	{
		yield return new WaitForSeconds(itemCooldown);
		ready = true;
		base.gameObject.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
	}
}
