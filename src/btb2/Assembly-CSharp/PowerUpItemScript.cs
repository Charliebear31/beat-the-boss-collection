using UnityEngine;

public class PowerUpItemScript : MonoBehaviour
{
	private PowerUpID powerUpID;

	public UIButton icon;

	public SpriteText title;

	public SpriteText description;

	public SpriteText timer;

	public void Start()
	{
	}

	public void Update()
	{
	}

	public void InitScript(PowerUpID iPowerUpID)
	{
		PowerUpInfo powerUpInfo = GameModel.instance.GetPowerUpInfo(iPowerUpID);
		powerUpID = iPowerUpID;
		title.Text = iPowerUpID.ToString();
		description.Text = "Description: " + iPowerUpID;
		timer.Text = powerUpInfo.startTime.TimeOfDay.ToString();
	}

	public void OnClick()
	{
		MonoBehaviour.print("OnClick power up: " + powerUpID);
	}
}
