using System.Collections.Generic;
using UnityEngine;

public class AarkiUIManager : MonoBehaviour
{
	private string _placementId = "YOUR_PLACEMENT_ID";

	private void OnGUI()
	{
		float num = 5f;
		float left = 5f;
		float width = ((Screen.width < 800 && Screen.height < 800) ? 160 : 320);
		float num2 = ((Screen.width < 800 && Screen.height < 800) ? 40 : 80);
		float num3 = num2 + 10f;
		if (GUI.Button(new Rect(left, num, width, num2), "Show Offer Wall"))
		{
			AarkiAndroid.showOfferWall(_placementId);
		}
		if (GUI.Button(new Rect(left, num += num3, width, num2), "Show Offer Wall with Options"))
		{
			Dictionary<string, string> dictionary = new Dictionary<string, string>();
			dictionary.Add("gender", "f");
			Dictionary<string, string> options = dictionary;
			AarkiAndroid.showOfferWall(_placementId, options);
		}
		if (GUI.Button(new Rect(left, num += num3, width, num2), "Set User Id"))
		{
			AarkiAndroid.setUserId("some_user_id");
		}
	}
}
