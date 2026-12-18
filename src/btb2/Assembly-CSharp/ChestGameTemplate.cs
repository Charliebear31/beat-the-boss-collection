public class ChestGameTemplate
{
	public int templateIndex { get; private set; }

	public int[] heartChests { get; private set; }

	public int[] coinChests { get; private set; }

	public int[] diamondChests { get; private set; }

	public WeaponPartRareness[] weaponPartChests { get; private set; }

	public ChestGameTemplate(int iIndex, int[] iHeartChests, int[] iCoinChests, int[] iDiamondChests, WeaponPartRareness[] iWeaponPartChests)
	{
		templateIndex = iIndex;
		heartChests = iHeartChests;
		coinChests = iCoinChests;
		diamondChests = iDiamondChests;
		weaponPartChests = iWeaponPartChests;
	}
}
