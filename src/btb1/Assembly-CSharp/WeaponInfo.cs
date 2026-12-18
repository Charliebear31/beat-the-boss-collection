public class WeaponInfo
{
	private WeaponType weaponType = WeaponType.None;

	private string[] weaponName = new string[GHConst.LANGUAGE_COUNT];

	public WeaponType WeaponType
	{
		get
		{
			return weaponType;
		}
		set
		{
			weaponType = value;
		}
	}

	public string[] WeaponName
	{
		get
		{
			return weaponName;
		}
		set
		{
			weaponName = value;
		}
	}

	public WeaponCategory WeaponCategory { get; set; }

	public int CurrentLevel { get; set; }

	public int MaxLevel { get; set; }

	public float[] CostCoin { get; set; }

	public float CostRealMoney { get; set; }

	public override string ToString()
	{
		string text = "Name:" + WeaponName;
		text = text + " Category:" + WeaponCategory;
		text = text + "  Current level:" + CurrentLevel;
		text = text + "  Max level:" + MaxLevel;
		string text2 = text;
		text = text2 + "  Cost Level0:" + CostCoin[0] + "  Level1:" + CostCoin[1] + "  Level2:" + CostCoin[2];
		return text + "  Cost Real Money:" + CostRealMoney;
	}
}
