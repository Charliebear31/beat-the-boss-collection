using System;
using System.Collections;
using UnityEngine;

public class BodyPart : MonoBehaviour
{
	private const float SLOW_UPDATE_FREQUENCY = 5f;

	public BossScript bossScript;

	public tk2dSprite bodyPartSprite;

	private float SLOW_DELTA;

	public string bodyPartWoundImagePrefix;

	public Vector3 originalPosition;

	public Quaternion originalRotation;

	private bool isOutSide;

	public bool isDoingSpecialOffScreenEffect;

	public BodyPartType bodyPartType;

	protected bool isBeingDragged;

	private Transform theTransform;

	private GameObject[] currentWounds;

	private bool isDisablingColliderShortly;

	private void Start()
	{
		Initialize();
		StartCoroutine(SlowUpdate(5f));
		DraggableObject component = base.gameObject.GetComponent<DraggableObject>();
		component.draggingObjectDelegate = (DraggableObject.DraggingObjectDelegate)Delegate.Combine(component.draggingObjectDelegate, new DraggableObject.DraggingObjectDelegate(BeingDraggedHandler));
		theTransform = base.transform;
	}

	private IEnumerator SlowUpdate(float frequency)
	{
		float timeToWait = 1f / frequency;
		while (base.gameObject.active)
		{
			yield return new WaitForSeconds(timeToWait);
			if (bossScript != null && !bossScript.isBossDrasticEffect)
			{
				float maxDistance = 10f;
				if ((theTransform.position.x > maxDistance || theTransform.position.x < -1f * maxDistance || theTransform.position.y > maxDistance || theTransform.position.y < -1f * maxDistance) && (bodyPartType == BodyPartType.Head || bodyPartType == BodyPartType.Body))
				{
					PlayScene.instance.ResetBossFromBeingTooFar();
				}
			}
		}
	}

	private void Update()
	{
	}

	protected virtual void OnTriggerExit(Collider iCollider)
	{
		if (iCollider.name.Equals("BoxSize") && !isDoingSpecialOffScreenEffect)
		{
			isOutSide = true;
			StopCoroutine("ResetBoss");
			StartCoroutine("ResetBoss");
		}
	}

	protected virtual void OnCollisionEnter(Collision iCollision)
	{
		if (bossScript != null && bossScript.isHopping && iCollision.gameObject.name == "BottomWall")
		{
			bossScript.HoppingLanded(this);
		}
		if ((bodyPartType != BodyPartType.Body && bodyPartType != 0) || iCollision.gameObject.layer != 12)
		{
			return;
		}
		float sqrMagnitude = iCollision.relativeVelocity.sqrMagnitude;
		if (sqrMagnitude > 70f)
		{
			float iVolume = 0.2f;
			if (UnityEngine.Random.value < 0.5f)
			{
				GHTool.PlaySound(Sound.soundPunch1, base.transform.position, iVolume);
			}
			else
			{
				GHTool.PlaySound(Sound.soundPunch2, base.transform.position, iVolume);
			}
			if (bossScript != null)
			{
				bossScript.AttackBoss(1f, 0.1f, WoundID.NoWound, WeaponID.None, this);
			}
		}
	}

	private IEnumerator ResetBoss()
	{
		yield return new WaitForSeconds(3f);
		if (!isOutSide)
		{
		}
	}

	private void Initialize()
	{
		currentWounds = new GameObject[GHConst.WOUND_ID_COUNT];
		SLOW_DELTA = 0.2f;
		originalPosition = base.transform.position;
		originalRotation = base.transform.rotation;
	}

	public tk2dSprite GetBodyPartSprite()
	{
		tk2dSprite component = bodyPartSprite;
		if (component == null)
		{
			component = base.gameObject.GetComponent<tk2dSprite>();
		}
		return component;
	}

	public void DisableColliderShortly()
	{
		if (!isDisablingColliderShortly)
		{
			isDisablingColliderShortly = true;
			StartCoroutine(DisableColliderShortlyEnum());
		}
	}

	private IEnumerator DisableColliderShortlyEnum()
	{
		bool currentColliderEnabled = base.collider.enabled;
		if (currentColliderEnabled)
		{
			base.collider.enabled = false;
		}
		yield return new WaitForSeconds(0.1f);
		if (currentColliderEnabled)
		{
			base.collider.enabled = true;
		}
		isDisablingColliderShortly = false;
	}

	public virtual void SetWoundSequence(int iSequence)
	{
		tk2dSprite tk2dSprite2 = GetBodyPartSprite();
		int spriteIdByName = tk2dSprite2.GetSpriteIdByName(bodyPartType.ToString() + iSequence);
		if (spriteIdByName != 0)
		{
			tk2dSprite2.spriteId = spriteIdByName;
			return;
		}
		for (int num = iSequence - 1; num >= 0; num--)
		{
			spriteIdByName = tk2dSprite2.GetSpriteIdByName(bodyPartType.ToString() + num);
			if (spriteIdByName != 0)
			{
				tk2dSprite2.spriteId = spriteIdByName;
				break;
			}
			if (bodyPartType == BodyPartType.LeftFoot)
			{
			}
		}
	}

	public void RemoveAllWounds()
	{
		for (int i = 0; i < GHConst.WOUND_ID_COUNT; i++)
		{
			if (currentWounds[i] != null)
			{
				UnityEngine.Object.Destroy(currentWounds[i]);
			}
		}
	}

	public void ApplyWound(GameObject iWoundPrefab, WoundID iWoundID, float iDur)
	{
		int num = GetWoundLevelByType(iWoundID) + 1;
		if (num == 0 || CheckIfWoundHasMoreLevel(iWoundID))
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(iWoundPrefab, new Vector3(0f, 0f, 0f), Quaternion.identity) as GameObject;
			if (gameObject != null)
			{
				WoundScript component = gameObject.GetComponent<WoundScript>();
				component.SetWoundImage(iWoundID, num);
				gameObject.transform.parent = base.transform;
				gameObject.transform.localScale = new Vector3(1f, 1f, 1f);
				gameObject.transform.rotation = base.transform.rotation;
				gameObject.transform.localPosition = new Vector3(0f, 0f, -0.006f);
				if (iDur > 0f)
				{
					component.SetWoundDestroyTime(iDur);
				}
				if (currentWounds[(int)iWoundID] != null)
				{
					UnityEngine.Object.Destroy(currentWounds[(int)iWoundID]);
				}
				currentWounds[(int)iWoundID] = gameObject;
			}
		}
		else
		{
			ResetWoundDestroyTimer(iWoundID);
		}
	}

	public void ApplyWound(WoundID iWoundID, float iDur)
	{
		GameObject gameObject = Resources.Load("Wounds/Wound_" + bodyPartType) as GameObject;
		if (gameObject != null)
		{
			ApplyWound(gameObject, iWoundID, iDur);
		}
	}

	public void ApplyWound(WoundID iWoundID)
	{
		GameObject gameObject = Resources.Load("Wounds/Wound_" + bodyPartType) as GameObject;
		if (gameObject != null)
		{
			ApplyWound(gameObject, iWoundID, -1f);
		}
	}

	protected void BeingDraggedHandler(bool iIsBeingDragged)
	{
		if (iIsBeingDragged != isBeingDragged && bossScript != null)
		{
			bossScript.SetBeingDragged(iIsBeingDragged);
			isBeingDragged = iIsBeingDragged;
		}
	}

	public WoundScript GetWoundScriptByType(WoundID iWoundID)
	{
		WoundScript result = null;
		if ((bool)currentWounds[(int)iWoundID])
		{
			result = currentWounds[(int)iWoundID].GetComponent<WoundScript>();
		}
		return result;
	}

	public int GetWoundLevelByType(WoundID iWoundID)
	{
		int result = -1;
		if ((bool)currentWounds[(int)iWoundID])
		{
			WoundScript component = currentWounds[(int)iWoundID].GetComponent<WoundScript>();
			result = component.woundLevel;
		}
		return result;
	}

	private bool CheckIfWoundHasMoreLevel(WoundID iWoundID)
	{
		bool result = false;
		if ((bool)currentWounds[(int)iWoundID])
		{
			WoundScript component = currentWounds[(int)iWoundID].GetComponent<WoundScript>();
			result = component.CheckIfWoundHasMoreLevel();
		}
		return result;
	}

	private void ResetWoundDestroyTimer(WoundID iWoundID)
	{
		if ((bool)currentWounds[(int)iWoundID])
		{
			WoundScript component = currentWounds[(int)iWoundID].GetComponent<WoundScript>();
			component.ResetWoundDestroyTimer();
		}
	}
}
