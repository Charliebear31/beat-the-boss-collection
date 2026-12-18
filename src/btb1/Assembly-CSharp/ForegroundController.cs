using UnityEngine;

public class ForegroundController : MonoBehaviour
{
	public GameObject brightLight;

	public GameObject blackCircle;

	public GameObject darkCover;

	private void Start()
	{
	}

	private void Update()
	{
	}

	public void ShowBrightLight(float iOpacity, float iFadeInDur, float iStayDur, float iFadeOutDur)
	{
		Vector3 position = brightLight.transform.position;
		position.z = -3f;
		brightLight.transform.position = position;
		GameController.instance.ghTool.FadeObject(brightLight, iOpacity, iFadeInDur, iStayDur, iFadeOutDur);
	}

	public void ShowBlackCircle(float iOpacity, float iFadeInDur, float iStayDur, float iFadeOutDur)
	{
		Vector3 position = blackCircle.transform.position;
		position.z = -0.3f;
		blackCircle.transform.position = position;
		GameController.instance.ghTool.FadeObject(blackCircle, iOpacity, iFadeInDur, iStayDur, iFadeOutDur);
	}

	public void FadeBlackCircle(float iOpacity, float iFadeDur)
	{
		Vector3 position = blackCircle.transform.position;
		position.z = -0.3f;
		blackCircle.transform.position = position;
		GameController.instance.ghTool.FadeTo(blackCircle, iOpacity, iFadeDur);
	}

	public void ShowDarkBackground(float iOpacity, float iDur)
	{
		Vector3 position = darkCover.transform.position;
		position.z = -0.3f;
		darkCover.transform.position = position;
		GameController.instance.ghTool.FadeTo(darkCover, iOpacity, iDur);
	}

	public void ShowDarkBackground(float iOpacity, float iFadeInDur, float iStayDur, float iFadeOutDur)
	{
		Vector3 position = darkCover.transform.position;
		position.z = -0.3f;
		darkCover.transform.position = position;
		GameController.instance.ghTool.FadeObject(darkCover, iOpacity, iFadeInDur, iStayDur, iFadeOutDur);
	}
}
