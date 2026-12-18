using System;
using UnityEngine;

public class KiipGUIManager : MonoBehaviour
{
	private void OnGUI()
	{
		float num = 5f;
		float left = 5f;
		float width = ((Screen.width < 960 && Screen.height < 960) ? 160 : 320);
		float num2 = ((Screen.width < 960 && Screen.height < 960) ? 40 : 80);
		float num3 = num2 + 10f;
		if (GUI.Button(new Rect(left, num, width, num2), "Save Moment"))
		{
			Kiip.saveMoment("my-moment-id");
		}
		if (GUI.Button(new Rect(left, num += num3, width, num2), "Save Another Moment"))
		{
			Kiip.saveMoment("moment-of-inertia");
		}
		if (GUI.Button(new Rect(left, num += num3, width, num2), "Save Moment with Value"))
		{
			Kiip.saveMoment("another-moment-id", 45.0);
		}
		if (GUI.Button(new Rect(left, num += num3, width, num2), "Set Kiip Properties"))
		{
			Kiip.instance.alias = "unique-alias";
			Kiip.instance.gender = "m";
			Kiip.instance.birthday = DateTime.Now;
			Kiip.instance.email = "someemail@email.net";
			Kiip.instance.interfaceOrientation = DeviceOrientation.LandscapeLeft;
			Kiip.instance.shouldAutoRotate = true;
		}
	}
}
