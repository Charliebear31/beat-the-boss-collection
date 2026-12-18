using System;
using System.Collections;
using UnityEngine;

public class BodyPart : MonoBehaviour
{
	public BossBodyPartLWF bossBodyPartLWF;

	public BossScript bossScript;

	private const float SLOW_UPDATE_FREQUENCY = 5f;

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
		if (bossBodyPartLWF == null)
		{
			bossBodyPartLWF = base.gameObject.GetComponent<BossBodyPartLWF>();
			if (bossBodyPartLWF == null)
			{
				Debug.LogError("Can't find BossBodyPartLWF on " + base.gameObject.name);
			}
		}
	}

	private IEnumerator SlowUpdate(float frequency)
	{
		float timeToWait = 1f / frequency;
		while (base.gameObject.activeSelf)
		{
			yield return new WaitForSeconds(timeToWait);
			if (bossScript != null && !bossScript.isBossDrasticEffect)
			{
				float num = 10f;
				if ((theTransform.position.x > num || theTransform.position.x < -1f * num || theTransform.position.y > num || theTransform.position.y < -1f * num) && (bodyPartType == BodyPartType.Head || bodyPartType == BodyPartType.Body))
				{
					PlayScene.instance.ResetBossFromBeingTooFar();
				}
			}
		}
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
			float num = 0.2f;
			if (UnityEngine.Random.value < 0.5f)
			{
				SoundManager.instance.PlaySound(SoundEnum.soundPunch1, base.transform.position);
			}
			else
			{
				SoundManager.instance.PlaySound(SoundEnum.soundPunch2, base.transform.position);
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
		bool currentColliderEnabled = GetComponent<Collider>().enabled;
		if (currentColliderEnabled)
		{
			GetComponent<Collider>().enabled = false;
		}
		yield return new WaitForSeconds(0.1f);
		if (currentColliderEnabled)
		{
			GetComponent<Collider>().enabled = true;
		}
		isDisablingColliderShortly = false;
	}

	protected void BeingDraggedHandler(bool iIsBeingDragged)
	{
		if (iIsBeingDragged != isBeingDragged && bossScript != null)
		{
			bossScript.SetBeingDragged(iIsBeingDragged);
			isBeingDragged = iIsBeingDragged;
		}
	}

	public void SetBodyPartColour(Color color)
	{
		bossBodyPartLWF.SetBodyPartColour(color);
	}

	public void SetWoundsColour(Color color)
	{
		bossBodyPartLWF.SetWoundsColour(color);
	}

	public void SetClothesColour(Color color)
	{
		bossBodyPartLWF.SetClothesColour(color);
	}

	public Color GetBodyPartColour()
	{
		return bossBodyPartLWF.GetBodyPartColour();
	}

	public Color GetWoundsColour()
	{
		return bossBodyPartLWF.GetWoundsColour();
	}

	public Color GetClothesColour()
	{
		return bossBodyPartLWF.GetClothesColour();
	}

	public void SetClothes(ClothingID clothingID)
	{
		if (bodyPartType != 0)
		{
			bossBodyPartLWF.SetClothing(clothingID, bodyPartType);
		}
	}

	public void SetShoes(ShoeID shoeID)
	{
		BossBodyPartLegLWF component = GetComponent<BossBodyPartLegLWF>();
		if (component != null)
		{
			component.LoadShoes(shoeID, bodyPartType, 0);
		}
	}

	public void SetBase(BossBaseID baseID)
	{
		bossBodyPartLWF.SetBase(baseID, bodyPartType);
	}

	public virtual void SetWoundSequence(int iSequence)
	{
		bossBodyPartLWF.UpdateWoundSequence(iSequence);
	}

	public void RemoveAllWounds()
	{
		bossBodyPartLWF.RemoveAllWounds();
	}

	public void ApplyWound(WoundID iWoundID, float iDur)
	{
		bossBodyPartLWF.ApplyWound(iWoundID, iDur);
	}

	public void ApplyWound(WoundID iWoundID)
	{
		bossBodyPartLWF.ApplyWound(iWoundID, -1f);
	}

	public WoundScript GetWoundScriptByType(WoundID iWoundID)
	{
		return bossBodyPartLWF.GetWoundScriptByType(iWoundID);
	}

	public int GetWoundLevelByType(WoundID iWoundID)
	{
		return bossBodyPartLWF.GetWoundLevelByType(iWoundID);
	}

	private bool CheckIfWoundHasMoreLevel(WoundID iWoundID)
	{
		return bossBodyPartLWF.CheckIfWoundHasMoreLevel(iWoundID);
	}

	private void ResetWoundDestroyTimer(WoundID iWoundID)
	{
		bossBodyPartLWF.ResetWoundDestroyTimer(iWoundID);
	}
}
