using System.Collections;
using UnityEngine;

public class LoadingScreenScript : MonoBehaviour
{
	public SpriteText LoadingLabel;

	public GameObject bossImage;

	public GameObject backgroundSprite;

	public GameObject swirly;

	public GameObject loadingText;

	public bool hasFailedToLoad;

	private void Start()
	{
		SetFont();
		PlayScene.instance.FPSCamera.enabled = false;
		PlayScene.instance.HUDCamera.enabled = false;
		if (bossImage != null)
		{
			bossImage.transform.localPosition = new Vector3(PlayScene.instance.mainCamera.aspect * PlayScene.instance.mainCamera.orthographicSize - 0.4f, 0.44f - PlayScene.instance.mainCamera.orthographicSize, bossImage.transform.localPosition.z);
		}
		StartCoroutine(GetStageLoadingStatus());
	}

	private void OnDestroy()
	{
		if (PlayScene.instance.FPSCamera != null)
		{
			PlayScene.instance.FPSCamera.enabled = true;
		}
		if (PlayScene.instance.HUDCamera != null)
		{
			PlayScene.instance.HUDCamera.enabled = true;
		}
	}

	private void SetFont()
	{
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetLoadingTextFont(LoadingLabel);
	}

	private void Update()
	{
	}

	public void SetText(string iText)
	{
		SpriteText component = LoadingLabel.GetComponent<SpriteText>();
		component.Text = iText;
	}

	private IEnumerator GetStageLoadingStatus()
	{
		SpriteText loadProgress = loadingText.GetComponent<SpriteText>();
		float randomStart = Random.Range(3, 11);
		float incCounter = 0f;
		loadProgress.Text = randomStart + "%";
		while (PlayScene.instance.IsStageLoading() && !hasFailedToLoad)
		{
			float randomTextNum = randomStart + incCounter + PlayScene.instance.GetStageLoadingPercentage() * 100f;
			if (randomTextNum > 100f)
			{
				randomTextNum = 100f;
			}
			loadProgress.Text = Mathf.Floor(randomTextNum) + "%";
			yield return new WaitForSeconds(0.3f);
			incCounter += 0.4f;
		}
		if (!hasFailedToLoad)
		{
			loadProgress.Text = 100 + "%";
		}
		else
		{
			loadProgress.Text = "......";
		}
		yield return new WaitForSeconds(1f);
		Object.Destroy(swirly);
		Object.Destroy(loadProgress);
		Object.Destroy(LoadingLabel);
		Object.Destroy(bossImage);
		yield return new WaitForSeconds(0.3f);
		GHTool.FadeTo(backgroundSprite, 0f, 1f);
		yield return new WaitForSeconds(1f);
		Object.Destroy(base.gameObject);
	}
}
