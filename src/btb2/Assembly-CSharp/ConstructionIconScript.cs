using UnityEngine;

public class ConstructionIconScript : MonoBehaviour
{
	public tk2dSprite progressBar;

	public void SetProgress(float percentage)
	{
		Vector3 one = Vector3.one;
		one.x = percentage;
		progressBar.scale = one;
	}

	private void Start()
	{
	}

	private void Update()
	{
	}
}
