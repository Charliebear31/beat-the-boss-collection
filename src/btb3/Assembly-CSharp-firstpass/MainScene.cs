using UnityEngine;

public class MainScene : MonoBehaviour
{
	private string title = "Enter title";

	private string message = "Enter message";

	private string delay = "0";

	private string rep = "0";

	private string error = "Set the repeating box to 0 or negative for one off notifications";

	private void OnGUI()
	{
		GUI.Box(new Rect(10f, 10f, 340f, 300f), "ELAN Demo");
		if (GUI.Button(new Rect(20f, 40f, 120f, 40f), "Send"))
		{
			if (long.TryParse(delay, out var result))
			{
				if (long.TryParse(rep, out var result2))
				{
					if (result2 <= 0)
					{
						ELANManager.SendNotification(title, message, result);
					}
					else
					{
						ELANManager.ScheduleRepeatingNotification(title, message, result, result2);
					}
					error = string.Empty;
				}
				else
				{
					error = "Repetition must be an integer!";
				}
			}
			else
			{
				error = "Delay must be an integer!";
			}
		}
		title = GUI.TextField(new Rect(20f, 90f, 120f, 40f), title, 15);
		message = GUI.TextField(new Rect(20f, 140f, 120f, 40f), message, 15);
		GUI.Label(new Rect(20f, 190f, 120f, 40f), "Delay");
		delay = GUI.TextField(new Rect(120f, 190f, 120f, 40f), delay, 15);
		GUI.Label(new Rect(20f, 240f, 120f, 40f), "Repetition");
		rep = GUI.TextField(new Rect(120f, 240f, 120f, 40f), rep, 15);
		if (GUI.Button(new Rect(20f, 320f, 120f, 40f), "Exit"))
		{
			Application.Quit();
		}
		GUI.Label(new Rect(20f, 380f, 300f, 40f), error);
		GUI.Box(new Rect(410f, 10f, 300f, 150f), "Cancel notifications");
		if (GUI.Button(new Rect(420f, 40f, 140f, 40f), "Cancel repeating"))
		{
			ELANManager.CancelRepeatingNotification();
		}
		if (GUI.Button(new Rect(420f, 90f, 140f, 40f), "Cancel ALL"))
		{
			ELANManager.CancelAllNotifications();
		}
	}
}
