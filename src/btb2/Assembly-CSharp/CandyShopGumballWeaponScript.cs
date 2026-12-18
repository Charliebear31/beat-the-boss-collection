using UnityEngine;

public class CandyShopGumballWeaponScript : FoodWeaponScript
{
	public Color[] colours;

	protected Color myColour = Color.white;

	public ParticleSystem destroyPS;

	protected override void Start()
	{
		base.Start();
		if (colours != null)
		{
			myColour = colours[Random.Range(0, colours.Length)];
			base.gameObject.GetComponent<tk2dSprite>().color = myColour;
		}
	}

	protected override void ShowFruitRemains(GameObject[] iRemains, Vector3 iPos, GameObject iObjectToAttach, float randomScale, float randomPos)
	{
		if (iRemains != null && iRemains.Length != 0)
		{
			Vector3 position = new Vector3(Random.Range(iPos.x - randomPos, iPos.x + randomPos), Random.Range(iPos.y - randomPos, iPos.y + randomPos), -1.006f);
			int num = (int)((float)iRemains.Length * Random.value);
			GameObject gameObject = Object.Instantiate(iRemains[num], position, Quaternion.identity) as GameObject;
			float angle = Random.value * 360f;
			gameObject.transform.Rotate(Vector3.forward, angle);
			gameObject.transform.parent = iObjectToAttach.transform;
			gameObject.GetComponent<tk2dSprite>().color = myColour;
		}
	}

	public override void DestroyWeapon()
	{
		destroyPS.startColor = myColour;
		destroyPS.gameObject.GetComponent<AutoDestroyObject>().enabled = true;
		destroyPS.transform.parent = null;
		destroyPS.Play();
		GHTool.PlaySound(explosionSounds, base.transform.position);
		base.DestroyWeapon();
	}
}
