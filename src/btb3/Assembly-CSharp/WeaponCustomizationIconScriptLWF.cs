public class WeaponCustomizationIconScriptLWF : WeaponCustomizationIconScript
{
	public WeaponLWFSprite weaponLWFSprite;

	public WeaponLWFSprite.Animations animationToPlay;

	protected override void Start()
	{
		base.Start();
		if (weaponLWFSprite == null)
		{
			weaponLWFSprite = GetComponent<WeaponLWFSprite>();
		}
		if (weaponLWFSprite == null)
		{
			weaponLWFSprite = GetComponentInChildren<WeaponLWFSprite>();
		}
		weaponLWFSprite.PlayAnimation(animationToPlay, looped: true);
	}
}
