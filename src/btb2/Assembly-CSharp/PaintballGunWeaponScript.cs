using UnityEngine;

public class PaintballGunWeaponScript : FPSWeaponScript
{
	public Color[] colours;

	protected Color myColour = Color.white;

	protected override void Start()
	{
		base.Start();
		if (colours != null)
		{
			myColour = colours[Random.Range(0, colours.Length)];
			base.gameObject.GetComponent<tk2dSprite>().color = myColour;
		}
	}

	protected override void AttackObject(GameObject iAttachToObject)
	{
		base.AttackObject(iAttachToObject);
		if (currentRemain != null)
		{
			tk2dSprite component = currentRemain.GetComponent<tk2dSprite>();
			if (component != null)
			{
				component.color = myColour;
			}
		}
	}
}
