using UnityEngine;

public class ArrowMultiColouredWeaponScript : ArrowWeaponScript
{
	public GameObject baseSprite;

	public Color[] colours;

	public bool coloursRestrictByLevel;

	public float colourRestrictPercentage = 0.7f;

	protected Color myColor = Color.white;

	protected override void Start()
	{
		base.Start();
		if (!(baseSprite == null) && baseSprite.GetComponent<tk2dSprite>() != null)
		{
			int num = Random.Range(0, (!coloursRestrictByLevel || base.weaponLevelInInt != 0) ? colours.Length : ((int)((float)colours.Length * colourRestrictPercentage)));
			myColor = colours[num];
			baseSprite.GetComponent<tk2dSprite>().color = myColor;
		}
	}
}
