using System;
using UnityEngine;

public class PowerUpInfo
{
	public PowerUpID powerUpID { get; private set; }

	public TimeSpan duration { get; private set; }

	public DateTime startTime { get; private set; }

	public float cost { get; private set; }

	public bool isOn { get; private set; }

	public string[] title { get; private set; }

	public string[] description { get; private set; }

	public PowerUpInfo(PowerUpID iPowerUpID, float iCost, bool iIsOn, string[] iTitle, string[] iDescription, TimeSpan iDuration)
	{
		powerUpID = iPowerUpID;
		title = iTitle;
		description = iDescription;
		duration = iDuration;
		cost = iCost;
		isOn = iIsOn;
	}

	public void StartPowerUp()
	{
		if (!isOn)
		{
			startTime = GameModel.instance.GetCurrentDateTime();
			isOn = true;
		}
		else
		{
			Debug.LogWarning(string.Concat("Power Up:", powerUpID, " is already on!"));
		}
	}

	private void Start()
	{
	}

	private void Update()
	{
	}
}
