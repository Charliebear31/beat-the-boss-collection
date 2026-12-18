using System.Collections;
using UnityEngine;

public class MapStageScript : MonoBehaviour
{
	public GameObject constructingPrefab;

	public StageID stageID = StageID.None;

	private Color lockedColour = new Color(0.3f, 0.3f, 0.3f, 0.7f);

	private bool isConstructing;

	public GameObject instantBuyPSPrefab;

	public GameObject buildNowIcon;

	public SpriteText buildNowText;

	public GameObject[] objectsToDisable;

	private void Start()
	{
		SetFont();
		StageInfo stageInfo = GameModel.instance.GetStageInfo(stageID);
		if (stageInfo == null)
		{
			return;
		}
		if (stageInfo.stageState == StageState.Unavailable)
		{
			if (stageInfo.reqStage == StageID.None || GameModel.instance.GetStageInfo(stageInfo.reqStage).stageState == StageState.Unlocked)
			{
				GameModel.instance.GetStageInfo(stageID).MakeStageAvailable();
				stageInfo = GameModel.instance.GetStageInfo(stageID);
			}
			else
			{
				tk2dSprite componentInChildren = GetComponentInChildren<tk2dSprite>();
				if (componentInChildren != null)
				{
					componentInChildren.color = Vector4.zero;
				}
			}
			DisableObjects();
		}
		if (stageInfo.stageState == StageState.Locked)
		{
			tk2dSprite componentInChildren2 = GetComponentInChildren<tk2dSprite>();
			if (componentInChildren2 != null)
			{
				componentInChildren2.color = lockedColour;
			}
			if (stageInfo.reqLevel <= GameModel.instance.playerInfo.level)
			{
				Debug.Log(stageInfo.GetStageName() + " show build now icon");
				if (buildNowIcon != null)
				{
					tk2dSlicedSprite component = buildNowIcon.GetComponent<tk2dSlicedSprite>();
					SpriteText componentInChildren3 = buildNowIcon.GetComponentInChildren<SpriteText>();
					if (componentInChildren3 != null && component != null)
					{
						component.color = Color.white;
						componentInChildren3.Color = Color.white;
						componentInChildren3.Text = Localization.GetLocalizedString(98);
					}
				}
			}
			DisableObjects();
		}
		else if (stageInfo.stageState == StageState.Constructing)
		{
			Color color = Color.white - lockedColour;
			float num = (float)((GameModel.instance.GetCurrentDateTime() - stageInfo.constructionStartTime).TotalSeconds / stageInfo.constructionDuration.TotalSeconds);
			color *= num;
			tk2dSprite componentInChildren4 = GetComponentInChildren<tk2dSprite>();
			if (componentInChildren4 != null)
			{
				componentInChildren4.color = lockedColour + color;
			}
			if (constructingPrefab != null)
			{
				GameObject gameObject = Object.Instantiate(constructingPrefab, base.transform.position + Vector3.back * 0.01f, base.transform.rotation) as GameObject;
				gameObject.transform.parent = base.transform;
				gameObject.GetComponent<ConstructionIconScript>().SetProgress(num);
			}
			isConstructing = true;
			DisableObjects();
		}
	}

	private void SetFont()
	{
		if (buildNowText != null)
		{
			FontModel fontModel = GameModel.instance.fontModel;
			fontModel.SetMapPulsateBuildNowFont(buildNowText);
		}
	}

	private void Update()
	{
		if (!isConstructing)
		{
			return;
		}
		Color color = Color.white - lockedColour;
		StageInfo stageInfo = GameModel.instance.GetStageInfo(stageID);
		if (stageInfo == null)
		{
			return;
		}
		float num = (float)((GameModel.instance.GetCurrentDateTime() - stageInfo.constructionStartTime).TotalSeconds / stageInfo.constructionDuration.TotalSeconds);
		color *= num;
		tk2dSprite componentInChildren = GetComponentInChildren<tk2dSprite>();
		if (componentInChildren != null)
		{
			componentInChildren.color = lockedColour + color;
		}
		ConstructionIconScript componentInChildren2 = GetComponentInChildren<ConstructionIconScript>();
		if (componentInChildren2 != null)
		{
			componentInChildren2.SetProgress(num);
		}
		if (num >= 1f)
		{
			isConstructing = false;
			if (componentInChildren2 != null)
			{
				Object.Destroy(componentInChildren2.gameObject);
			}
			GameModel.instance.GetStageInfo(stageID).UnlockAfterConstruction();
			if (instantBuyPSPrefab != null)
			{
				Object.Instantiate(instantBuyPSPrefab, base.transform.position, Quaternion.identity);
				GHTool.PlaySound(Sound.soundGetItem);
			}
			EnableObjects();
		}
	}

	public void updateStageState()
	{
		StageInfo stageInfo = GameModel.instance.GetStageInfo(stageID);
		if (stageInfo == null)
		{
			return;
		}
		if (stageInfo.stageState == StageState.Locked)
		{
			tk2dSprite componentInChildren = GetComponentInChildren<tk2dSprite>();
			if (componentInChildren != null)
			{
				componentInChildren.color = lockedColour;
			}
		}
		else if (stageInfo.stageState == StageState.Constructing)
		{
			if (buildNowIcon != null)
			{
				Object.Destroy(buildNowIcon);
			}
			Color color = Color.white - lockedColour;
			float num = (float)((GameModel.instance.GetCurrentDateTime() - stageInfo.constructionStartTime).TotalSeconds / stageInfo.constructionDuration.TotalSeconds);
			color *= num;
			tk2dSprite componentInChildren2 = GetComponentInChildren<tk2dSprite>();
			if (componentInChildren2 != null)
			{
				componentInChildren2.color = lockedColour + color;
			}
			if (constructingPrefab != null)
			{
				GameObject gameObject = Object.Instantiate(constructingPrefab, base.transform.position + Vector3.back * 0.01f, base.transform.rotation) as GameObject;
				gameObject.transform.parent = base.transform;
				gameObject.GetComponent<ConstructionIconScript>().SetProgress(num);
			}
			isConstructing = true;
		}
		else if (stageInfo.stageState == StageState.Unavailable)
		{
			tk2dSprite componentInChildren3 = GetComponentInChildren<tk2dSprite>();
			if (componentInChildren3 != null)
			{
				componentInChildren3.color = Vector4.zero;
			}
		}
		else
		{
			if (stageInfo.stageState != StageState.Unlocked)
			{
				return;
			}
			if (isConstructing)
			{
				isConstructing = false;
				ConstructionIconScript componentInChildren4 = GetComponentInChildren<ConstructionIconScript>();
				if (componentInChildren4 != null)
				{
					Object.Destroy(componentInChildren4.gameObject);
				}
			}
			tk2dSprite componentInChildren5 = GetComponentInChildren<tk2dSprite>();
			if (componentInChildren5 != null)
			{
				componentInChildren5.color = Color.white;
			}
			EnableObjects();
		}
	}

	public void doInstantBuyAnimation()
	{
		StartCoroutine(instantBuyAnimationHelper(1f));
		if (instantBuyPSPrefab != null)
		{
			Object.Instantiate(instantBuyPSPrefab, base.transform.position, Quaternion.identity);
			GHTool.PlaySound(Sound.soundGetItem);
		}
		if (buildNowIcon != null)
		{
			Object.Destroy(buildNowIcon);
		}
	}

	protected IEnumerator instantBuyAnimationHelper(float time)
	{
		tk2dSprite mySprite = GetComponentInChildren<tk2dSprite>();
		Color difference = Color.white - mySprite.color;
		Color original = mySprite.color;
		int iterations = 50;
		for (int i = 0; i < iterations; i++)
		{
			mySprite.color = original + difference * i / iterations;
			yield return new WaitForSeconds(time / (float)iterations);
		}
		EnableObjects();
	}

	public bool getIsConstructing()
	{
		return isConstructing;
	}

	protected void DisableObjects()
	{
		if (objectsToDisable.Length <= 0)
		{
			return;
		}
		GameObject[] array = objectsToDisable;
		foreach (GameObject gameObject in array)
		{
			if (!(gameObject == null))
			{
				tk2dSprite component = gameObject.GetComponent<tk2dSprite>();
				FadeScript component2 = gameObject.GetComponent<FadeScript>();
				ParticleSystem component3 = gameObject.GetComponent<ParticleSystem>();
				if (component != null)
				{
					component.color = lockedColour;
				}
				if (component2 != null)
				{
					component2.enabled = false;
				}
				if (component3 != null)
				{
					component3.enableEmission = false;
				}
			}
		}
	}

	protected void EnableObjects()
	{
		if (objectsToDisable.Length <= 0)
		{
			return;
		}
		GameObject[] array = objectsToDisable;
		foreach (GameObject gameObject in array)
		{
			if (!(gameObject == null))
			{
				tk2dSprite component = gameObject.GetComponent<tk2dSprite>();
				FadeScript component2 = gameObject.GetComponent<FadeScript>();
				ParticleSystem component3 = gameObject.GetComponent<ParticleSystem>();
				if (component != null)
				{
					component.color = Color.white;
				}
				if (component2 != null)
				{
					component2.enabled = true;
				}
				if (component3 != null)
				{
					component3.enableEmission = true;
					component3.Play();
				}
			}
		}
	}
}
