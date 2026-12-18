using System.Collections;
using UnityEngine;

public class LoadingModel : MonoBehaviour
{
	private static LoadingModel sharedInstance;

	private bool isPrivacyAccepted;

	public GameObject gdprPanelPrefab;

	public GameObject busySpinGO;

	public GameObject loadingGO;

	private Transform theTransform;

	private bool isLoadingScene = true;

	private GameState gameState;

	private Vector3 shownPos;

	private Vector3 hiddenPos = new Vector3(0f, 0f, 2000f);

	private int busySpinCount;

	private float currentZOffset;

	private bool privacyPanelShown;

	private bool isShowingBusySpinForDuration;

	public static LoadingModel instance => sharedInstance;

	private void Awake()
	{
		sharedInstance = this;
		Object.DontDestroyOnLoad(base.gameObject);
		theTransform = base.transform;
		theTransform.position = new Vector3(0f, 0f, -45f);
		UpdateBusySpin();
		CheckIsLoadingScene();
	}

	private void Start()
	{
		Screen.sleepTimeout = -1;
		if (isLoadingScene)
		{
			StartCoroutine(LoadMainGameSoon());
		}
	}

	public void SetPrivacyAccepted()
	{
		PlayerPrefs.SetInt(GHConst.GDPR_SAVE_KEY, 1);
		PlayerPrefs.Save();
		isPrivacyAccepted = true;
	}

	private IEnumerator LoadMainGameSoon()
	{
		if (PlayerPrefs.GetInt(GHConst.GDPR_SAVE_KEY, 0) == 0)
		{
			Object.Instantiate(gdprPanelPrefab, new Vector3(0f, 0f, -50f), Quaternion.identity);
			while (!isPrivacyAccepted)
			{
				yield return new WaitForSeconds(0.1f);
			}
		}
		Application.LoadLevel("PlayScene");
	}

	private void CheckIsLoadingScene()
	{
		bool flag = false;
		if (GameObject.Find("GameModel") == null)
		{
			flag = true;
		}
		isLoadingScene = flag;
	}

	public void ShowBusySpin()
	{
		busySpinCount++;
		UpdateBusySpin();
	}

	public void StopBusySpin()
	{
		busySpinCount--;
		UpdateBusySpin();
	}

	public void ShowBusySpinForDuration(float iDuration)
	{
		if (!isShowingBusySpinForDuration)
		{
			isShowingBusySpinForDuration = true;
			StartCoroutine(ShowBusySpinForDurationAction(iDuration));
		}
	}

	private IEnumerator ShowBusySpinForDurationAction(float iDuration)
	{
		busySpinGO.SetActive(value: true);
		yield return new WaitForSeconds(iDuration);
		isShowingBusySpinForDuration = false;
		UpdateBusySpin();
	}

	private void UpdateBusySpin()
	{
		if (busySpinCount > 0)
		{
			busySpinGO.SetActive(value: true);
		}
		else if (!isShowingBusySpinForDuration)
		{
			busySpinGO.SetActive(value: false);
		}
	}

	public void SetPanelToFrontOfLoadingModel(Transform iPanelTransform)
	{
		currentZOffset -= 5f;
		Vector3 position = iPanelTransform.position;
		position.z = base.transform.position.z - 4f + currentZOffset;
		iPanelTransform.position = position;
	}

	private void ShowLoadingPanel(bool iShow)
	{
		if (iShow)
		{
			theTransform.position = shownPos;
		}
		else
		{
			theTransform.position = hiddenPos;
		}
	}

	public void DoneLoadingGame()
	{
		theTransform.position = new Vector3(HUD.instance.transform.position.x, HUD.instance.transform.position.y, theTransform.position.z);
		shownPos = theTransform.position;
		StartCoroutine(HideLoadingModelSoon());
	}

	private IEnumerator HideLoadingModelSoon()
	{
		yield return new WaitForSeconds(0.1f);
		Object.Destroy(loadingGO);
		busySpinGO.SetActive(value: false);
		Resources.UnloadUnusedAssets();
	}
}
