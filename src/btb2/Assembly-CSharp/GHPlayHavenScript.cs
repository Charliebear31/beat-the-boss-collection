using UnityEngine;

public class GHPlayHavenScript : MonoBehaviour
{
	private void Start()
	{
	}

	private void Update()
	{
	}

	private void OnPlayHavenContentDismissed()
	{
		MonoBehaviour.print("GH: PH dismissed in GHPlayHvenScript");
		MonoBehaviour.print(base.gameObject.name + " PH dismissed");
	}

	public void ShowPlacement()
	{
		base.gameObject.SendMessage("RequestPlayHavenContent");
	}
}
