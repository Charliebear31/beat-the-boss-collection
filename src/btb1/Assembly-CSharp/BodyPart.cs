using System.Collections;
using UnityEngine;

public class BodyPart : MonoBehaviour
{
	private const float SLOW_UPDATE_FREQUENCY = 5f;

	public BodyPartType bodyPartType;

	public int parentBossID;

	public CostumeType costumeType;

	private float SLOW_DELTA;

	public string bodyPartWoundImagePrefix;

	public Vector3 originalPosition;

	public Quaternion originalRotation;

	private bool isOutSide;

	public BossController bossController;

	private GameObject[] currentWounds;

	private void Start()
	{
		Initialize();
	}

	private IEnumerator SlowUpdate(float frequency)
	{
		float timeToWait = 1f / frequency;
		while (base.gameObject.active)
		{
			yield return new WaitForSeconds(timeToWait);
		}
	}

	private void Update()
	{
	}

	protected virtual void OnTriggerExit(Collider iCollider)
	{
		if (iCollider.name.Equals("BoxSize"))
		{
			isOutSide = true;
			StopCoroutine("ResetBoss");
			StartCoroutine("ResetBoss");
		}
	}

	private IEnumerator ResetBoss()
	{
		yield return new WaitForSeconds(3f);
		if (isOutSide && GameController.instance.GetTutorialCount(TutorialType.IntroResetBoss) < 5)
		{
			new MessageShowHint(26, TutorialType.IntroResetBoss);
		}
	}

	protected virtual void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.name.Equals("BoxSize"))
		{
			isOutSide = false;
		}
	}

	private void Initialize()
	{
		InitializePrefabs();
		currentWounds = new GameObject[GHConst.DAMAGE_TYPE_COUNT];
		SLOW_DELTA = 0.2f;
		originalPosition = base.transform.position;
		originalRotation = base.transform.rotation;
	}

	private void InitializePrefabs()
	{
	}

	public virtual void SetWoundSequence(int iSequence)
	{
		tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
		int spriteIdByName = component.GetSpriteIdByName(bodyPartType.ToString() + iSequence);
		if (spriteIdByName != 0)
		{
			component.spriteId = spriteIdByName;
			return;
		}
		for (int num = iSequence - 1; num >= 0; num--)
		{
			spriteIdByName = component.GetSpriteIdByName(bodyPartType.ToString() + num);
			if (spriteIdByName != 0)
			{
				component.spriteId = spriteIdByName;
				break;
			}
			if (bodyPartType == BodyPartType.LeftFoot)
			{
			}
		}
	}

	public tk2dSprite GetBodyPartSprite()
	{
		return base.gameObject.GetComponent<tk2dSprite>();
	}

	public void RemoveAllWounds()
	{
		for (int i = 0; i < GHConst.DAMAGE_TYPE_COUNT; i++)
		{
			if (currentWounds[i] != null)
			{
				Object.Destroy(currentWounds[i]);
			}
		}
	}

	public void ApplyWound(GameObject iWoundPrefab, WoundType iWoundType, float iDur)
	{
		int num = GetWoundLevelByType(iWoundType) + 1;
		if (num == 0 || CheckIfWoundHasMoreLevel(iWoundType))
		{
			GameObject gameObject = Object.Instantiate(iWoundPrefab, new Vector3(0f, 0f, 0f), Quaternion.identity) as GameObject;
			if (gameObject != null)
			{
				WoundScript component = gameObject.GetComponent<WoundScript>();
				component.SetWoundImage(iWoundType, num);
				gameObject.transform.parent = base.transform;
				gameObject.transform.rotation = base.transform.rotation;
				gameObject.transform.localPosition = new Vector3(0f, 0f, -0.002f);
				if (iDur > 0f)
				{
					component.SetWoundDestroyTime(iDur);
				}
				if (currentWounds[(int)iWoundType] != null)
				{
					Object.Destroy(currentWounds[(int)iWoundType]);
				}
				currentWounds[(int)iWoundType] = gameObject;
			}
		}
		else
		{
			ResetWoundDestroyTimer(iWoundType);
		}
	}

	public void ApplyWound(int iWoundSet, WoundType iWoundType, float iDur)
	{
		GameObject gameObject = Resources.Load("Prefabs/Random Wounds/Wound_" + iWoundSet + "_" + bodyPartType.ToString()) as GameObject;
		if (gameObject != null)
		{
			ApplyWound(gameObject, iWoundType, iDur);
		}
	}

	public void ApplyWound(int iWoundSet, WoundType iWoundType)
	{
		GameObject gameObject = Resources.Load("Prefabs/Random Wounds/Wound_" + iWoundSet + "_" + bodyPartType.ToString()) as GameObject;
		if (gameObject != null)
		{
			ApplyWound(gameObject, iWoundType, -1f);
		}
	}

	public bool isBeingDragged()
	{
		return base.gameObject.GetComponent<GHDraggableObject>().isBeingDragged;
	}

	public WoundScript GetWoundScriptByType(WoundType iWoundType)
	{
		WoundScript result = null;
		if ((bool)currentWounds[(int)iWoundType])
		{
			result = currentWounds[(int)iWoundType].GetComponent<WoundScript>();
		}
		return result;
	}

	public int GetWoundLevelByType(WoundType iWoundType)
	{
		int result = -1;
		if ((bool)currentWounds[(int)iWoundType])
		{
			WoundScript component = currentWounds[(int)iWoundType].GetComponent<WoundScript>();
			result = component.woundLevel;
		}
		return result;
	}

	private bool CheckIfWoundHasMoreLevel(WoundType iWoundType)
	{
		bool result = false;
		if ((bool)currentWounds[(int)iWoundType])
		{
			WoundScript component = currentWounds[(int)iWoundType].GetComponent<WoundScript>();
			result = component.CheckIfWoundHasMoreLevel();
		}
		return result;
	}

	private void ResetWoundDestroyTimer(WoundType iWoundType)
	{
		if ((bool)currentWounds[(int)iWoundType])
		{
			WoundScript component = currentWounds[(int)iWoundType].GetComponent<WoundScript>();
			component.ResetWoundDestroyTimer();
		}
	}
}
