using UnityEngine;

public class CandyShopGumballBomb : BombBombWeaponScript
{
	public Color[] colours;

	protected Color myColour = Color.white;

	protected override void Start()
	{
		if (colours != null)
		{
			myColour = colours[Random.Range(0, colours.Length)];
			base.gameObject.GetComponent<tk2dSprite>().color = myColour;
		}
		base.Start();
	}
}
