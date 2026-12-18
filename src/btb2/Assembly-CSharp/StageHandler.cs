using UnityEngine;

public class StageHandler : MonoBehaviour
{
	public delegate void StageChangedDelegate(StageID iStageID);

	private StageScript currentStage;

	public static StageChangedDelegate stageChangedDelegate;

	private void Awake()
	{
	}

	private void Start()
	{
	}

	private void Update()
	{
	}

	public StageID GetCurrentStageID()
	{
		StageID result = StageID.None;
		if (currentStage != null)
		{
			result = currentStage.stageID;
		}
		return result;
	}

	public StageScript GetCurrentStage()
	{
		return currentStage;
	}

	public void SelectStage(StageID iStageID)
	{
		if (GetCurrentStageID() == iStageID)
		{
			GHTool.Log(string.Concat("Stage ", iStageID, " is not changed because selected SAME stage."));
		}
		else
		{
			SpawnStage(iStageID);
		}
	}

	private void SpawnStage(StageID iStageID)
	{
		if (currentStage != null)
		{
			Object.Destroy(currentStage.gameObject);
		}
		Resources.UnloadUnusedAssets();
		if (PlayScene.instance.IsStageBundled(iStageID))
		{
			if (PlayScene.instance.IsStageLoadable(iStageID))
			{
				PlayScene.instance.RequestStageFromBundle(iStageID);
			}
			else
			{
				SpawnStage(StageID.HighSchool);
			}
			return;
		}
		GameObject gameObject = Resources.Load("Stages/Stage" + iStageID) as GameObject;
		if (gameObject != null)
		{
			GameObject gameObject2 = Object.Instantiate(gameObject) as GameObject;
			gameObject2.name = "Stage" + iStageID;
			currentStage = gameObject2.GetComponent<StageScript>();
			currentStage.stageID = iStageID;
			if (stageChangedDelegate != null)
			{
				stageChangedDelegate(iStageID);
			}
		}
		else
		{
			Debug.LogError("Cannot find StagePrefab to load!");
		}
	}

	public void LoadStageFromAssetBundleRequested(AssetBundleRequest assetBundleRequested, StageID iStageID)
	{
		GameObject gameObject = Object.Instantiate(assetBundleRequested.asset as GameObject) as GameObject;
		gameObject.name = "Stage" + iStageID;
		currentStage = gameObject.GetComponent<StageScript>();
		currentStage.stageID = iStageID;
		if (stageChangedDelegate != null)
		{
			stageChangedDelegate(iStageID);
		}
	}

	public void ResetStage()
	{
		SpawnStage(GetCurrentStageID());
	}

	public void LoadDefaultStage()
	{
		SpawnStage(StageID.HighSchool);
	}

	public void RemoveCurrentStage()
	{
		if (currentStage != null)
		{
			Object.Destroy(currentStage.gameObject);
		}
	}

	public bool IsBackWall(Vector3 iPos)
	{
		bool result = false;
		if (currentStage != null)
		{
			result = currentStage.IsBackWall(iPos);
		}
		return result;
	}

	public void InitStagePreload(StageID iStageID)
	{
	}

	public void CreateEffectOnWall()
	{
	}
}
