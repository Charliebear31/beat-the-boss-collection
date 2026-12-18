using System;
using UnityEngine;

public class BossZitWeaponScript : MonoBehaviour
{
	public delegate void RemoveZit(int zitId);

	private int growthSize = 1;

	public int zitID;

	public RemoveZit removeZit;

	public bool isLeft;

	private bool zitHasPopped;

	public GameObject zitPS;

	public BossScript boss;

	private void Start()
	{
		AutoDestroyObject component = GetComponent<AutoDestroyObject>();
		component.destroyObjectCall = (AutoDestroyObject.DestroyObjectCall)Delegate.Combine(component.destroyObjectCall, new AutoDestroyObject.DestroyObjectCall(DestroyObjectCallHandler));
		DetonatableObjectScript component2 = base.gameObject.GetComponent<DetonatableObjectScript>();
		component2.detonateCall = (DetonatableObjectScript.DetonateCall)Delegate.Combine(component2.detonateCall, new DetonatableObjectScript.DetonateCall(DetonateCallHandler));
		DraggableObject component3 = base.gameObject.GetComponent<DraggableObject>();
		component3.draggingObjectDelegate = (DraggableObject.DraggingObjectDelegate)Delegate.Combine(component3.draggingObjectDelegate, new DraggableObject.DraggingObjectDelegate(DraggingObjectHandler));
	}

	private void Update()
	{
	}

	public void GrowZit()
	{
		try
		{
			growthSize++;
			GHTool.ChangeSprite(base.gameObject, "Zit" + growthSize);
			if (growthSize >= 3 && !zitHasPopped)
			{
				GameObject gameObject = UnityEngine.Object.Instantiate(zitPS) as GameObject;
				gameObject.transform.position = base.gameObject.transform.position;
				gameObject.transform.parent = base.gameObject.transform;
				gameObject.GetComponent<PotatoChipsBossZitWeaponScript>().switchDirection(isLeft);
				boss.PlaySurpriseAction();
				zitHasPopped = true;
			}
		}
		catch (Exception)
		{
		}
	}

	public void DetonateCallHandler()
	{
		if (growthSize >= 2 && !zitHasPopped)
		{
			GHTool.ChangeSprite(base.gameObject, "Zit" + (growthSize + 1));
			GameObject gameObject = UnityEngine.Object.Instantiate(zitPS) as GameObject;
			gameObject.transform.position = base.gameObject.transform.position;
			gameObject.transform.parent = base.gameObject.transform;
			gameObject.GetComponent<PotatoChipsBossZitWeaponScript>().switchDirection(isLeft);
			boss.PlaySurpriseAction();
			zitHasPopped = true;
		}
	}

	public void DraggingObjectHandler(bool dragflag)
	{
		if (dragflag)
		{
			DetonateCallHandler();
		}
	}

	public void DestroyObjectCallHandler()
	{
		try
		{
			removeZit(zitID);
		}
		catch (Exception)
		{
		}
	}

	public virtual void touchBegan(Vector3 iPosition)
	{
		DetonateCallHandler();
	}
}
